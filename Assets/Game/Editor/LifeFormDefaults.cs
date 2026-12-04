using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LongMemory.EditorTools
{
    /// <summary>
    /// Writes the journey's starting life forms as assets in Assets/Game/Data/Forms and lists them in
    /// <see cref="JourneySettings"/>. Forms that already exist are left alone, so a designer's edits are kept.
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
                    f.Title = "Protocell"; f.Epithet = "A membrane with an appetite";
                    f.Blurb = "A speck in a warm pool. Everything smaller than you is food; everything bigger is weather.";
                    f.Hint = "WASD or hold the left mouse button to drift. Touch anything smaller than you to take it in.";
                    f.Size = 0.3f; f.GrowsTo = 1.7f; f.GrowthNeeded = 30f; f.Speed = 3.2f; f.Acceleration = 0.3f; f.TurnRate = 400f; f.Vigor = 3f;
                    f.Body = new Color(0.55f, 0.75f, 0.68f); f.Accent = new Color(0.8f, 0.86f, 0.72f);
                    f.Width = 0.9f; f.Height = 0.7f; f.Segments = 1; f.Undulation = 0f; f.Cilia = 14;
                }),
                Make("02 Diatom", f =>
                {
                    f.Title = "Diatom"; f.Epithet = "A glass house that drinks the light";
                    f.Blurb = "Silica walls and a hunger for the sun. The beams that reach the pool floor feed you now.";
                    f.Hint = "Rest in the sunbeams to feed on light. Your spines prick anything that bites you.";
                    f.Size = 0.75f; f.GrowsTo = 1.6f; f.GrowthNeeded = 45f; f.Speed = 2.8f; f.Acceleration = 0.35f; f.TurnRate = 300f; f.Vigor = 3f;
                    f.Knacks = Knack.Bask | Knack.Spines;
                    f.Body = new Color(0.78f, 0.72f, 0.42f); f.Accent = new Color(0.9f, 0.88f, 0.74f); f.Glow = new Color(0.25f, 0.22f, 0.05f);
                    f.Width = 1f; f.Height = 0.35f; f.Segments = 1; f.Undulation = 0f; f.Spines = 12; f.SpineLength = 0.42f;
                }),
                Make("03 Krill", f =>
                {
                    f.Title = "Krill"; f.Epithet = "Lit from within, and quick";
                    f.Blurb = "A jointed body, a tail that can throw you clear, and lights along your sides that the deep can see.";
                    f.Hint = "Space to dash: a flick of the tail. Hunters are fast, but not that fast.";
                    f.Size = 1.9f; f.GrowsTo = 1.6f; f.GrowthNeeded = 60f; f.Speed = 4f; f.Acceleration = 0.25f; f.TurnRate = 420f; f.Vigor = 4f;
                    f.Knacks = Knack.Dash;
                    f.Body = new Color(0.85f, 0.5f, 0.42f); f.Accent = new Color(0.95f, 0.72f, 0.56f); f.Glow = new Color(0.2f, 0.45f, 0.7f);
                    f.Width = 0.32f; f.Height = 0.3f; f.Segments = 6; f.Taper = 0.6f; f.Undulation = 4f;
                    f.LegPairs = 5; f.LegLength = 0.22f; f.AntennaLength = 0.55f; f.TailFan = true; f.Eyes = true;
                }),
                Make("04 Shrimp", f =>
                {
                    f.Title = "Shrimp"; f.Epithet = "Armour, and a reason to use it";
                    f.Blurb = "Plated and patient. Your claws take things you would once have fled from.";
                    f.Hint = "Right mouse button or F to snap your claws: they kill prey up to half again your size.";
                    f.Size = 4.5f; f.GrowsTo = 1.6f; f.GrowthNeeded = 80f; f.Speed = 4f; f.Acceleration = 0.3f; f.TurnRate = 360f; f.Vigor = 5f;
                    f.Knacks = Knack.Snap;
                    f.Body = new Color(0.72f, 0.55f, 0.42f); f.Accent = new Color(0.9f, 0.62f, 0.4f);
                    f.Width = 0.3f; f.Height = 0.28f; f.Segments = 7; f.Taper = 0.55f; f.Undulation = 3f;
                    f.LegPairs = 5; f.LegLength = 0.25f; f.AntennaLength = 0.9f; f.Claws = true; f.TailFan = true; f.Eyes = true; f.EyeStalks = true;
                }),
                Make("05 Crawler", f =>
                {
                    f.Title = "Crawler"; f.Epithet = "Lungs, of a kind";
                    f.Blurb = "Legs that can hold you up out of the water, and a body that can breathe air for a while. The beach is open.";
                    f.Hint = "Walk up the beach to the cairn on the dunes. Puddles keep you wet. Watch for shadows.";
                    f.Size = 11f; f.GrowsTo = 1.3f; f.GrowthNeeded = 60f; f.Speed = 1.8f; f.Acceleration = 0.35f; f.TurnRate = 300f; f.Vigor = 6f;
                    f.Knacks = Knack.Breathe; f.Habitat = Habitat.Amphibious;
                    f.Body = new Color(0.45f, 0.52f, 0.4f); f.Accent = new Color(0.62f, 0.56f, 0.42f);
                    f.Width = 0.42f; f.Height = 0.3f; f.Segments = 5; f.Taper = 0.5f; f.Undulation = 5f;
                    f.LegPairs = 3; f.LegLength = 0.42f; f.AntennaLength = 0.4f; f.Eyes = true; f.EyeStalks = true;
                }),
            };
            var wildlife = new List<LifeForm>
            {
                Make("Wild Sand Hopper", f =>
                {
                    f.Title = "Sand hopper"; f.Epithet = "Quick on the wet sand"; f.Blurb = "It lives on what the tide leaves behind.";
                    f.Size = 3.5f; f.GrowsTo = 1f; f.Speed = 5f; f.Vigor = 2f; f.Habitat = Habitat.Amphibious;
                    f.Body = new Color(0.78f, 0.72f, 0.6f); f.Accent = new Color(0.66f, 0.6f, 0.5f);
                    f.Width = 0.34f; f.Height = 0.3f; f.Segments = 5; f.Taper = 0.5f; f.Undulation = 2f;
                    f.LegPairs = 4; f.LegLength = 0.3f; f.AntennaLength = 0.4f; f.Eyes = true;
                }),
                Make("Wild Lamprey", f =>
                {
                    f.Title = "Lamprey"; f.Epithet = "A mouth with a body behind it"; f.Blurb = "It owns the deep end of the pool.";
                    f.Size = 26f; f.GrowsTo = 1.2f; f.Speed = 3f; f.Vigor = 8f; f.TurnRate = 200f;
                    f.Body = new Color(0.25f, 0.3f, 0.33f); f.Accent = new Color(0.5f, 0.5f, 0.45f);
                    f.Width = 0.12f; f.Height = 0.12f; f.Segments = 9; f.Taper = 0.6f; f.Undulation = 14f; f.Eyes = true;
                }),
            };

            if (settings != null)
            {
                if (settings.Forms.Count == 0) settings.Forms.AddRange(forms);
                if (settings.Wildlife.Count == 0) settings.Wildlife.AddRange(wildlife);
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
