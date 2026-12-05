using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LongMemory.EditorTools
{
    /// <summary>
    /// Writes the tide's default creature bodies as assets in Assets/Game/Data/Forms and lists them in
    /// <see cref="JourneySettings.Bodies"/>. Forms that already exist are left alone, so a designer's edits are kept.
    /// </summary>
    public static class LifeFormDefaults
    {
        const string Folder = "Assets/Game/Data/Forms";

        [MenuItem("From Cells/Create Default Life Forms")]
        public static void Create()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Game/Data", "Forms");
            Core.EditorTools.SettingsAssetCreator.CreateMissingAssets();
            var settings = Resources.Load<JourneySettings>(JourneySettings.ResourcePath);

            var forms = new List<LifeForm>
            {
                Make("01 Protocell", f =>
                {
                    f.Blurb = "A speck in a warm pool. Everything smaller than you is food; everything bigger is weather.";
                    f.Size = 0.3f; f.Speed = 3.2f; f.Acceleration = 0.3f; f.TurnRate = 400f; f.Vigor = 3f;
                    f.Body = new Color(0.55f, 0.75f, 0.68f); f.Accent = new Color(0.8f, 0.86f, 0.72f);
                    f.Width = 0.9f; f.Height = 0.7f; f.Segments = 1; f.Undulation = 0f; f.Cilia = 14;
                }),
                Make("02 Diatom", f =>
                {
                    f.Blurb = "Silica walls and a hunger for the sun. The beams that reach the pool floor feed you now.";
                    f.Size = 0.75f; f.Speed = 2.8f; f.Acceleration = 0.35f; f.TurnRate = 300f; f.Vigor = 3f;
                    f.Body = new Color(0.78f, 0.72f, 0.42f); f.Accent = new Color(0.9f, 0.88f, 0.74f); f.Glow = new Color(0.25f, 0.22f, 0.05f);
                    f.Width = 1f; f.Height = 0.35f; f.Segments = 1; f.Undulation = 0f; f.Spines = 12; f.SpineLength = 0.42f;
                }),
                Make("03 Krill", f =>
                {
                    f.Blurb = "A jointed body, a tail that can throw you clear, and lights along your sides that the deep can see.";
                    f.Size = 1.9f; f.Speed = 4f; f.Acceleration = 0.25f; f.TurnRate = 420f; f.Vigor = 4f;
                    f.Body = new Color(0.85f, 0.5f, 0.42f); f.Accent = new Color(0.95f, 0.72f, 0.56f); f.Glow = new Color(0.2f, 0.45f, 0.7f);
                    f.Width = 0.32f; f.Height = 0.3f; f.Segments = 6; f.Taper = 0.6f; f.Undulation = 4f;
                    f.LegPairs = 5; f.LegLength = 0.22f; f.AntennaLength = 0.55f; f.TailFan = true; f.Eyes = true;
                }),
                Make("04 Shrimp", f =>
                {
                    f.Blurb = "Plated and patient. Your claws take things you would once have fled from.";
                    f.Size = 4.5f; f.Speed = 4f; f.Acceleration = 0.3f; f.TurnRate = 360f; f.Vigor = 5f;
                    f.Body = new Color(0.72f, 0.55f, 0.42f); f.Accent = new Color(0.9f, 0.62f, 0.4f);
                    f.Width = 0.3f; f.Height = 0.28f; f.Segments = 7; f.Taper = 0.55f; f.Undulation = 3f;
                    f.LegPairs = 5; f.LegLength = 0.25f; f.AntennaLength = 0.9f; f.Claws = true; f.TailFan = true; f.Eyes = true; f.EyeStalks = true;
                }),
                Make("05 Crawler", f =>
                {
                    f.Blurb = "Legs that can hold you up out of the water, and a body that can breathe air for a while. The beach is open.";
                    f.Size = 11f; f.Speed = 1.8f; f.Acceleration = 0.35f; f.TurnRate = 300f; f.Vigor = 6f;
                    f.Habitat = Habitat.Amphibious;
                    f.Body = new Color(0.45f, 0.52f, 0.4f); f.Accent = new Color(0.62f, 0.56f, 0.42f);
                    f.Width = 0.42f; f.Height = 0.3f; f.Segments = 5; f.Taper = 0.5f; f.Undulation = 5f;
                    f.LegPairs = 3; f.LegLength = 0.42f; f.AntennaLength = 0.4f; f.Eyes = true; f.EyeStalks = true;
                }),
            };
            var wildlife = new List<LifeForm>
            {
                Make("Wild Sand Hopper", f =>
                {
                    f.Size = 3.5f; f.Speed = 5f; f.Vigor = 2f; f.Habitat = Habitat.Amphibious;
                    f.Body = new Color(0.78f, 0.72f, 0.6f); f.Accent = new Color(0.66f, 0.6f, 0.5f);
                    f.Width = 0.34f; f.Height = 0.3f; f.Segments = 5; f.Taper = 0.5f; f.Undulation = 2f;
                    f.LegPairs = 4; f.LegLength = 0.3f; f.AntennaLength = 0.4f; f.Eyes = true;
                }),
                Make("Wild Lamprey", f =>
                {
                    f.Size = 26f; f.Speed = 3f; f.Vigor = 8f; f.TurnRate = 200f;
                    f.Body = new Color(0.25f, 0.3f, 0.33f); f.Accent = new Color(0.5f, 0.5f, 0.45f);
                    f.Width = 0.12f; f.Height = 0.12f; f.Segments = 9; f.Taper = 0.6f; f.Undulation = 14f; f.Eyes = true;
                }),
            };

            if (settings != null)
            {
                foreach (var f in forms) if (!settings.Bodies.Contains(f)) settings.Bodies.Add(f);
                foreach (var f in wildlife) if (!settings.Bodies.Contains(f)) settings.Bodies.Add(f);
                EditorUtility.SetDirty(settings);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Life forms ready in {Folder}.");
        }

        static LifeForm Make(string file, Action<LifeForm> fill)
        {
            string path = $"{Folder}/{file}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<LifeForm>(path);
            if (existing != null) return existing;
            var f = ScriptableObject.CreateInstance<LifeForm>();
            fill(f);
            AssetDatabase.CreateAsset(f, path);
            return f;
        }
    }
}
