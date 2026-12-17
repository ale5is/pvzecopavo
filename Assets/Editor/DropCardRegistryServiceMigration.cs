using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pavo.EditorAudit
{
    public static class DropCardRegistryServiceMigration
    {
        private sealed class TestCard : IDropCardLifecycleItem
        {
            public bool IsDropCardAlive { get; set; } = true;
            public int DropOnlineId { get; set; }
            public int ColliderUpdates { get; private set; }
            public bool ColliderEnabled { get; private set; }
            public int SyncCount { get; private set; }
            public int CancelCount { get; private set; }
            public int DestroyCount { get; private set; }

            public void SetDropColliderEnabled(bool enabled)
            {
                ColliderEnabled = enabled;
                ColliderUpdates++;
            }

            public void ApplyDropSynchronization(SocketSave.SynItem syn) => SyncCount++;
            public void CancelDropPlacement() => CancelCount++;
            public void DestroyDropCard() => DestroyCount++;
        }

        public static void ValidateCurrentProject()
        {
            DropCardRegistryService registry = new DropCardRegistryService();
            TestCard first = new TestCard { DropOnlineId = 12 };
            TestCard second = new TestCard { DropOnlineId = 12 };
            TestCard third = new TestCard { DropOnlineId = 13 };
            TestCard destroyed = new TestCard { DropOnlineId = 12, IsDropCardAlive = false };
            registry.Register(first);
            registry.Register(second);
            registry.Register(third);
            registry.Register(destroyed);
            registry.Register(null);

            registry.SetCollidersEnabled(false);
            if (first.ColliderUpdates != 1 || first.ColliderEnabled ||
                second.ColliderUpdates != 1 || third.ColliderUpdates != 1 ||
                destroyed.ColliderUpdates != 0)
                throw new InvalidOperationException("Drop-card collider fan-out did not skip dead entries and update every live card.");

            registry.Synchronize(null);
            if (first.SyncCount != 0 || second.SyncCount != 0)
                throw new InvalidOperationException("Null drop-card synchronization unexpectedly reached a card.");

            SocketSave.SynItem syn = new SocketSave.SynItem { OnlineId = 12 };
            registry.Synchronize(syn);
            if (first.SyncCount != 1 || second.SyncCount != 0)
                throw new InvalidOperationException("Drop-card synchronization did not stop at the first matching OnlineId.");

            registry.CancelAllPlacement();
            if (first.CancelCount != 1 || second.CancelCount != 1 || third.CancelCount != 1 || destroyed.CancelCount != 0)
                throw new InvalidOperationException("Drop-card placement cancellation did not visit each live entry exactly once.");

            if (!registry.Remove(second) || registry.Remove(second))
                throw new InvalidOperationException("Drop-card removal did not report the actual registry mutation.");

            registry.DestroyAll();
            if (first.DestroyCount != 1 || second.DestroyCount != 0 || third.DestroyCount != 1 || destroyed.DestroyCount != 0)
                throw new InvalidOperationException("Drop-card teardown did not destroy each remaining live card exactly once.");
            registry.Register(first);
            registry.DestroyAll();
            if (first.DestroyCount != 2)
                throw new InvalidOperationException("Drop-card registry was not cleared after teardown.");

            Debug.Log("[DropCardRegistryServiceMigration] PASS: collider fan-out, null/dead entries, first-match synchronization, cancellation, removal and teardown.");
        }
    }
}
