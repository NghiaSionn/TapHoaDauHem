using System;
using System.Collections.Generic;
using TapHoa.Logic.Feature;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>One person who does all the work that is in <see cref="Staffed"/>.</summary>
    /// <example><code>helpers.Staffed.Add(HelperRole.Shelves);</code></example>
    internal sealed class FakeHelpers : IHelpers
    {
        private static readonly HelperDef Worker = new HelperDef("help_a", "A", "Hi", false);

        public event Action<HelperDef> Met { add { } remove { } }

        public event Action ShiftChanged { add { } remove { } }

        public HashSet<HelperRole> Staffed { get; } = new HashSet<HelperRole>();

        public IReadOnlyList<HelperDef> All { get; } = new[] { Worker };

        public int KnownCount => 1;

        public int NextPrice => 0;

        public float StarChance => 0f;

        public int KnocksToStar => 0;

        public event Action<HelperDef> GotBetter { add { } remove { } }

        public Dictionary<HelperRole, int> Work { get; } = new Dictionary<HelperRole, int>();

        public float Pace { get; set; } = 1f;

        public int SkillOf(string id) => 0;

        public float PaceOf(HelperRole role) => Pace;

        public void AddWork(HelperRole role) => Work[role] = (Work.TryGetValue(role, out int done) ? done : 0) + 1;

        public HelperDef At(HelperRole role) => Staffed.Contains(role) ? Worker : null;

        public HelperRole RoleOf(string id) => HelperRole.Resting;

        public bool Knows(string id) => true;

        public void SetRole(string id, HelperRole role)
        {
        }

        public void SendOn(string id)
        {
        }

        public KnockAnswer CanKnock() => KnockAnswer.NotYet;

        public KnockAnswer TryKnock(out HelperDef person)
        {
            person = null;
            return KnockAnswer.NotYet;
        }
    }
}
