using System.Collections.Generic;
using SocketSave;

/// <summary>
/// Minimal lifecycle surface for world/conveyor cards tracked by SeedBank.
/// The card component owns Unity presentation and destruction details.
/// </summary>
public interface IDropCardLifecycleItem
{
    bool IsDropCardAlive { get; }
    int DropOnlineId { get; }
    void SetDropColliderEnabled(bool enabled);
    void ApplyDropSynchronization(SynItem syn);
    void CancelDropPlacement();
    void DestroyDropCard();
}

/// <summary>
/// Tracks transient drop, sky and conveyor cards and fans lifecycle operations
/// out to them without owning their spawning, presentation or network authority.
/// </summary>
public sealed class DropCardRegistryService
{
    private readonly List<IDropCardLifecycleItem> cards =
        new List<IDropCardLifecycleItem>();

    public void Register(IDropCardLifecycleItem card)
    {
        if (card != null && card.IsDropCardAlive)
            cards.Add(card);
    }

    public bool Remove(IDropCardLifecycleItem card)
    {
        return card != null && cards.Remove(card);
    }

    public void SetCollidersEnabled(bool enabled)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null && cards[i].IsDropCardAlive)
                cards[i].SetDropColliderEnabled(enabled);
        }
    }

    public void Synchronize(SynItem syn)
    {
        if (syn == null)
            return;

        for (int i = 0; i < cards.Count; i++)
        {
            IDropCardLifecycleItem card = cards[i];
            if (card != null && card.IsDropCardAlive && card.DropOnlineId == syn.OnlineId)
            {
                card.ApplyDropSynchronization(syn);
                break;
            }
        }
    }

    public void CancelAllPlacement()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null && cards[i].IsDropCardAlive)
                cards[i].CancelDropPlacement();
        }
    }

    public void DestroyAll()
    {
        for (int i = cards.Count - 1; i >= 0; i--)
        {
            if (cards[i] != null && cards[i].IsDropCardAlive)
                cards[i].DestroyDropCard();
        }

        cards.Clear();
    }
}
