using Plunkiva.Core;
using UnityEngine;

namespace TinyRex.CameraControl
{
    /// <summary>
    /// Tiny Rex's town camera: the kit's <see cref="IsoCamera"/> (drag, pinch, zoom out to fit the town, rooms framed
    /// above windows on every device) with the room walls fading as you zoom in close (global shader value read by the
    /// ToonWall material). Kept as its own class so the scene and TownView keep pointing at it.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class IsoCameraController : IsoCamera
    {
        protected override string CloseUpShaderValue => "_TinyRexWallFade";
    }
}
