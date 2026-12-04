using System;
using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// The player's progress along the forms of the journey: which form it wears, how much it has grown
    /// in it, and how big that makes it. Plain C#: the stage shows it, this decides it.
    /// </summary>
    public sealed class LifeCycle
    {
        readonly IReadOnlyList<LifeForm> _forms;
        bool _announcedReady;

        /// <summary>Raised the moment the current form has grown enough to change.</summary>
        public event Action Ripened;
        /// <summary>Raised after the body changes, with the old form and the new one.</summary>
        public event Action<LifeForm, LifeForm> Changed;

        public LifeCycle(IReadOnlyList<LifeForm> forms)
        {
            if (forms == null || forms.Count == 0) throw new ArgumentException("A life cycle needs at least one form.");
            _forms = forms;
        }

        public int Index { get; private set; }
        public LifeForm Form => _forms[Index];
        public int Count => _forms.Count;
        public float Growth { get; private set; }

        /// <summary>The last form never ripens; its goal lies elsewhere.</summary>
        public bool IsFinal => Index == _forms.Count - 1;

        /// <summary>0 to 1 through the current form.</summary>
        public float Progress => Mathf.Clamp01(Growth / Mathf.Max(0.01f, Form.GrowthNeeded));

        /// <summary>Whether the body is ready to change into the next form.</summary>
        public bool Ripe => !IsFinal && Growth >= Form.GrowthNeeded;

        /// <summary>Body length in metres: grows from the form's size towards <see cref="LifeForm.GrowsTo"/>.</summary>
        public float Size => Form.Size * Mathf.Lerp(1f, Form.GrowsTo, Progress);

        /// <summary>Every knack worn so far, so a later form never forgets an earlier verb.</summary>
        public Knack Knacks
        {
            get
            {
                var k = Knack.None;
                for (int i = 0; i <= Index; i++) k |= _forms[i].Knacks;
                return k;
            }
        }

        public bool Has(Knack knack) => (Knacks & knack) != 0;

        public LifeForm Next => IsFinal ? null : _forms[Index + 1];

        public void Feed(float amount)
        {
            if (amount <= 0f) return;
            Growth = Mathf.Min(Growth + amount, Form.GrowthNeeded);
            if (Ripe && !_announcedReady)
            {
                _announcedReady = true;
                Ripened?.Invoke();
            }
        }

        /// <summary>Loses a share of this form's growth, as when the body is broken apart.</summary>
        public void Lose(float share)
        {
            Growth = Mathf.Max(0f, Growth - Form.GrowthNeeded * Mathf.Clamp01(share));
            if (!Ripe) _announcedReady = false;
        }

        /// <summary>Becomes the next form, starting it with no growth. Does nothing on the last form.</summary>
        public void Advance()
        {
            if (IsFinal) return;
            var was = Form;
            Index++;
            Growth = 0f;
            _announcedReady = false;
            Changed?.Invoke(was, Form);
        }
    }

    /// <summary>Who may eat whom: decided by size alone, so a glance at two bodies tells you.</summary>
    public static class SizeRules
    {
        static JourneySettings Tuning => JourneySettings.Instance;

        /// <summary>Whether an eater of one size can swallow a body of another just by touching it.</summary>
        public static bool CanEat(float eater, float food) => food <= eater * Tuning.EatRatio;

        /// <summary>Whether a body is big enough to hunt one of the other size.</summary>
        public static bool Threatens(float hunter, float prey) => hunter >= prey * Tuning.ThreatRatio;

        /// <summary>Whether a claw strike can kill a body of the other size.</summary>
        public static bool CanSnap(float eater, float food) => food <= eater * Tuning.SnapRatio;

        /// <summary>Growth from eating a body: bigger meals are worth more.</summary>
        public static float Meal(float eater, float food) => Tuning.MealGrowth * Mathf.Clamp(food / Mathf.Max(0.001f, eater), 0.1f, 2f) * 2f;
    }
}
