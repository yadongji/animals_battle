using System;
using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Config.Gen;

namespace ArenaAnimals.Config
{
    public static class ConfigTables
    {
        public static readonly Dictionary<int, AnimalConfig> Animals = new();
        public static readonly Dictionary<int, ItemConfig> Items = new();
        public static readonly Dictionary<int, ArenaMapConfig> Maps = new();
        public static ArenaTuning Tuning { get; private set; }
        public static void Load()
        {
            Tuning = Resources.Load<ArenaTuning>("ArenaTuning");
            if (!Tuning) throw new InvalidOperationException("Missing ArenaTuning asset. Run ArenaAnimals/Create Phase1 Greybox Scene.");
            Animals.Clear(); Items.Clear(); Maps.Clear();
            foreach (var row in JsonUtility.FromJson<TbAnimalData>(Read("animals")).rows) Animals.Add(row.id, row);
            foreach (var row in JsonUtility.FromJson<TbItemData>(Read("items")).rows) Items.Add(row.id, row);
            foreach (var row in JsonUtility.FromJson<TbArenaMapData>(Read("arena_maps")).rows) Maps.Add(row.id, row);
        }
        private static string Read(string name)
        {
            var asset = Resources.Load<TextAsset>("ConfigData/" + name);
            if (!asset) throw new InvalidOperationException("Missing generated config: " + name);
            return asset.text;
        }
    }
}
