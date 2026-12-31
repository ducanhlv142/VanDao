using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The boards by the road, and what hangs on them. Reads all of it and changes nothing.</summary>
    public sealed partial class StageView
    {
        // Called between the first and the last thing of a land, so it shares their pool.
        void ShowFame(World w)
        {
            if (!w.HasPoster || w.OnRiver || w.Dreaming) return;
            Vector2 at = w.PosterIn(w.Place).board.ToUnity();
            if (Vector2.Distance(at, playerAt) > 18) return;
            int order = OrderAt(at.y);
            LandThing("poster_board", at, order);
            if (w.NamesakeEnd != "own") LandThing("poster_old", at, order + 1);
            int sheets = Mathf.Min(2, w.WantedCount);
            for (int i = 0; i < sheets; i++) LandThing("poster_sheet_" + i, at, order + 2);
            if (w.NoteWaits(w.Place)) LandThing("poster_note", at + new Vector2(0, 0.012f * Mathf.Sin(time * 3)), order + 3);
        }
    }
}
