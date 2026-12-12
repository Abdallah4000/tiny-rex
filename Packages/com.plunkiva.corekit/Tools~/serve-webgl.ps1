# Plunkiva Core Kit - run the Unity WebGL build that is in THIS folder.
# Put this file (and serve-webgl.bat) next to the build's index.html and double-click serve-webgl.bat.
# It serves this folder at http://localhost:8080 and opens it in your browser. Close the window to stop.

$Folder = $PSScriptRoot
$Port = 8080

if (-not (Test-Path "$Folder\index.html")) {
    Write-Host "No index.html next to this script. Put it inside the WebGL build folder." -ForegroundColor Red
    exit 1
}

# File types the browser needs to know.
$types = @{
    ".html" = "text/html"; ".js" = "application/javascript"; ".wasm" = "application/wasm"
    ".json" = "application/json"; ".css" = "text/css"; ".png" = "image/png"; ".ico" = "image/x-icon"
}

# Listen on every network card (PC + Wi-Fi). Plain TCP: no administrator rights needed.
$server = New-Object System.Net.Sockets.TcpListener([System.Net.IPAddress]::Any, $Port)
$server.Start()

Write-Host "Running: $Folder"
Write-Host "PC:      http://localhost:$Port/" -ForegroundColor Green
foreach ($ip in (Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -notlike "127.*" -and $_.IPAddress -notlike "169.254.*" })) {
    Write-Host "Phone:   http://$($ip.IPAddress):$Port/" -ForegroundColor Green
}
Write-Host "Close this window to stop."

Start-Process "http://localhost:$Port/"

while ($true) {
    $client = $server.AcceptTcpClient()
    try {
        $stream = $client.GetStream()
        $reader = New-Object System.IO.StreamReader($stream)

        # First line looks like: GET /Build/Game.wasm HTTP/1.1  -> take the path, ignore the rest.
        $path = ($reader.ReadLine() -split " ")[1]
        $path = [Uri]::UnescapeDataString(($path -split "\?")[0]).TrimStart("/")
        if ($path -eq "") { $path = "index.html" }
        $file = Join-Path $Folder $path

        if ($path -notmatch "\.\." -and (Test-Path $file -PathType Leaf)) {   # ".." = never leave this folder
            $body = [System.IO.File]::ReadAllBytes($file)
            $type = $types[[System.IO.Path]::GetExtension($file).ToLower()]
            if (-not $type) { $type = "application/octet-stream" }
            $status = "200 OK"
        } else {
            $body = [System.Text.Encoding]::ASCII.GetBytes("Not found")
            $type = "text/plain"
            $status = "404 Not Found"
        }

        $header = "HTTP/1.1 $status`r`nContent-Type: $type`r`nContent-Length: $($body.Length)`r`nCache-Control: no-store`r`nConnection: close`r`n`r`n"
        $headerBytes = [System.Text.Encoding]::ASCII.GetBytes($header)
        $stream.Write($headerBytes, 0, $headerBytes.Length)
        $stream.Write($body, 0, $body.Length)
        Write-Host "$status  $path"
    } catch {
        # The browser closed the connection early - ignore.
    } finally {
        $client.Close()
    }
}
