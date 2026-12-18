using System;
using UnityEngine;

namespace Depot
{
    // One Inspector row includes both the printed ticket and the short HUD label.
    [CreateAssetMenu(menuName = "DO NOT DROP/Tickets")]
    public sealed class TicketCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Ticket
        {
            public Contract contract;
            public string location, title;
            [TextArea(2, 3)] public string instructions;
            public string controls, quotaLabel;
        }

        public Ticket[] tickets;
        public Ticket this[Contract job] => tickets[(int)job];

        internal static TicketCatalog Load()
        {
            var list = Resources.Load<TicketCatalog>("Tickets");
            if (!list || list.tickets?.Length != Enum.GetValues(typeof(Contract)).Length)
                throw new InvalidOperationException("Tickets.asset must list every contract.");
            for (int i = 0; i < list.tickets.Length; i++)
            {
                var item = list.tickets[i];
                if (item == null || (int)item.contract != i || string.IsNullOrWhiteSpace(item.title) ||
                    string.IsNullOrWhiteSpace(item.location) || string.IsNullOrWhiteSpace(item.instructions) ||
                    string.IsNullOrWhiteSpace(item.controls) || string.IsNullOrWhiteSpace(item.quotaLabel))
                    throw new InvalidOperationException($"Missing or misplaced ticket {i + 1} in Tickets.asset.");
            }
            return list;
        }
    }
}
