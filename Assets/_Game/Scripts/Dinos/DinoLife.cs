using System;
using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Core;
using TinyRex.Economy;
using TinyRex.Town;

namespace TinyRex.Dinos
{
    /// <summary>
    /// Dino rules (plain C#): eggs and hatching, needs that slowly drop, growing up through Baby → Kid → Teen → Adult
    /// while cared for, and need refills from visits. Walking and choosing where to go is done by DinoAgent.
    /// </summary>
    public sealed class DinoLife
    {
        private readonly TownModel town;
        private readonly DinoConfig config;
        private readonly Func<SaveData> data;
        private readonly Wallet wallet;
        private readonly EventBus bus;
        private readonly Random rng;
        private readonly List<DinoState> dinos = new List<DinoState>();

        public DinoConfig Config => config;

        public DinoLife(TownModel town, DinoConfig config, Func<SaveData> data, Wallet wallet, EventBus bus, int seed)
        {
            this.town = town;
            this.config = config;
            this.data = data;
            this.wallet = wallet;
            this.bus = bus;
            rng = seed != 0 ? new Random(seed) : new Random();
            Rebuild();
        }

        /// <summary>(Re)reads dinos from the save; gives the starter eggs on a new game.</summary>
        public void Rebuild()
        {
            dinos.Clear();
            SaveData d = data();
            d.dinos ??= new List<DinoSave>();
            foreach (DinoSave s in d.dinos)
            {
                DinoSpecies sp = FindSpecies(s.species);
                if (sp != null) dinos.Add(new DinoState(sp, s));
            }
            if (!d.starterGiftGiven)
            {
                d.starterGiftGiven = true;
                wallet.Add(CurrencyType.Eggs, config.startEggs);
            }
        }

        public IReadOnlyList<DinoState> All => dinos;
        public int Count => dinos.Count;
        public DinoState Find(string id) => dinos.Find(x => x.Id == id);
        public DinoSpecies FindSpecies(string id) => config.species.Find(s => s != null && s.id == id);

        // ---------- eggs ----------
        public bool NurseryOpen
        {
            get
            {
                foreach (BuildingState b in town.Buildings)
                    if (b.Unlocked && b.Def.need == NeedType.Sleep) return true;
                return false;
            }
        }

        public bool CanHatch(out string reason)
        {
            reason = null;
            if (wallet.Get(CurrencyType.Eggs) < 1) reason = "No eggs";
            else if (Count >= config.maxDinos) reason = "Town is full";
            else if (!NurseryOpen) reason = "Nursery is closed";
            return reason == null;
        }

        public DinoState Hatch()
        {
            if (!CanHatch(out _) || !wallet.TrySpend(CurrencyType.Eggs, 1)) return null;
            DinoSpecies sp = RollSpecies();
            if (sp == null) return null;
            SaveData d = data();
            var save = new DinoSave
            {
                id = (d.nextDinoId++).ToString(),
                species = sp.id,
                variant = sp.variants.Count > 0 ? rng.Next(sp.variants.Count) : 0,
                needs = new float[DinoText.NeedCount],
            };
            for (int i = 0; i < save.needs.Length; i++) save.needs[i] = 70f + (float)rng.NextDouble() * 30f;
            d.dinos.Add(save);
            var dino = new DinoState(sp, save);
            dinos.Add(dino);
            bus?.Publish(new DinoHatched(dino.Id));
            return dino;
        }

        private DinoSpecies RollSpecies()
        {
            double total = 0;
            foreach (DinoSpecies s in config.species) if (s != null) total += s.hatchWeight;
            double roll = rng.NextDouble() * total;
            foreach (DinoSpecies s in config.species)
            {
                if (s == null) continue;
                roll -= s.hatchWeight;
                if (roll <= 0) return s;
            }
            return config.species.Find(s => s != null);
        }

        public BigNumber EggCoinPrice => BigNumber.FromDouble(config.eggBasePrice) * BigNumber.Pow(config.eggPriceGrowth, data().eggsBought);

        public bool TryBuyEggWithCoins()
        {
            if (!wallet.TrySpend(CurrencyType.Coins, EggCoinPrice)) return false;
            data().eggsBought++;
            wallet.Add(CurrencyType.Eggs, 1);
            return true;
        }

        /// <summary>Seconds until the next free gift egg (0 = ready). The first one comes giftEggHours after the first launch.</summary>
        public double GiftEggSecondsLeft(long nowUtcTicks)
        {
            SaveData d = data();
            long from = d.lastGiftEggUtcTicks > 0 ? d.lastGiftEggUtcTicks : d.createdUtcTicks;
            if (from <= 0) return 0;
            double since = (nowUtcTicks - from) / (double)System.TimeSpan.TicksPerSecond;
            return System.Math.Max(0.0, config.giftEggHours * 3600.0 - since);
        }

        /// <summary>Takes the free gift egg if it's ready; the next one is giftEggHours from now.</summary>
        public bool TryClaimGiftEgg(long nowUtcTicks)
        {
            if (GiftEggSecondsLeft(nowUtcTicks) > 0) return false;
            data().lastGiftEggUtcTicks = nowUtcTicks;
            wallet.Add(CurrencyType.Eggs, 1);
            return true;
        }

        public bool TryBuyEggsWithGems(int count)
        {
            if (count <= 0 || !wallet.TrySpend(CurrencyType.Gems, config.eggGemPrice * count)) return false;
            wallet.Add(CurrencyType.Eggs, count);
            return true;
        }

        // ---------- needs & growing up ----------
        /// <summary>True when an open building refills this need (other needs are ignored until then).</summary>
        public bool NeedServed(NeedType need)
        {
            foreach (BuildingState b in town.Buildings)
                if (b.Unlocked && b.Def.need == need) return true;
            return false;
        }

        /// <summary>Average of the needs that can currently be refilled (100 if none).</summary>
        public float CareLevel(DinoState d)
        {
            float sum = 0;
            int n = 0;
            for (int i = 0; i < DinoText.NeedCount; i++)
            {
                if (!NeedServed((NeedType)i)) continue;
                sum += d.Save.needs[i];
                n++;
            }
            return n == 0 ? 100f : sum / n;
        }

        /// <summary>Most urgent servable need below the urgent level, or null.</summary>
        public NeedType? UrgentNeed(DinoState d)
        {
            NeedType? best = null;
            float lowest = config.urgentNeed;
            for (int i = 0; i < DinoText.NeedCount; i++)
            {
                if (!NeedServed((NeedType)i) || d.Save.needs[i] >= lowest) continue;
                lowest = d.Save.needs[i];
                best = (NeedType)i;
            }
            return best;
        }

        public void Tick(float dt)
        {
            foreach (DinoState d in dinos)
            {
                if (d.HasJob) continue; // workers are busy and happy
                for (int i = 0; i < DinoText.NeedCount; i++)
                    d.Save.needs[i] = Math.Max(0f, d.Save.needs[i] - config.needDecayPerSecond * dt);
                if (d.IsAdult || d.Save.stage >= config.stageSeconds.Length) continue;
                if (CareLevel(d) < config.growNeedThreshold) continue;
                d.Save.growth += dt / Math.Max(1f, config.stageSeconds[d.Save.stage]);
                if (d.Save.growth < 1f) continue;
                d.Save.growth = 0f;
                d.Save.stage++;
                bus?.Publish(new DinoGrewUp(d.Id, d.Save.stage));
            }
        }

        /// <summary>A visit finished: refill the need and pay the building's visit bonus.</summary>
        public void CompleteVisit(DinoState d, BuildingState b)
        {
            if (d == null || b == null) return;
            d.Save.needs[(int)b.Def.need] = config.needAfterVisit;
            town.VisitBonus(b);
        }

        public float StageScale(DinoState d)
        {
            int s = Math.Min(d.Save.stage, config.stageScale.Length - 1);
            return s >= 0 ? config.stageScale[s] : 1f;
        }
    }
}
