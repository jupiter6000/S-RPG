using System;

// Page navigation rules (Phase 1.5 8.2), kept apart from the UI so they can be tested:
//   Previous is disabled on the first page;
//   Next becomes Start Battle on the final page.
public sealed class TutorialNavigator
{
    public int PageCount { get; }
    public int Current { get; private set; }

    public TutorialNavigator(int pageCount)
    {
        PageCount = Math.Max(0, pageCount);
    }

    public bool CanGoPrevious => Current > 0;
    public bool IsLastPage => PageCount == 0 || Current >= PageCount - 1;

    public void Reset() => Current = 0;

    public bool Previous()
    {
        if (!CanGoPrevious)
            return false;

        Current--;
        return true;
    }

    // Returns false on the last page: the caller starts the battle instead.
    public bool Next()
    {
        if (IsLastPage)
            return false;

        Current++;
        return true;
    }
}
