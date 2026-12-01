using UnityEngine;

namespace Gameplay.Board
{
    /// <summary>
    /// The few ripples the grid shader draws at once (CC-018.6): a pulse of light running along the grid lines out
    /// from a merge. A fixed set of slots, laid out as the two vector arrays the shader reads (<see cref="A"/>: centre
    /// in grid units, start time, reach in cells; <see cref="B"/>: strength, seconds, front width in cells), so
    /// starting a ripple allocates nothing. A ripple's start can be in the future (the merge lands a moment after the
    /// move); a slot is free once its ripple has finished. When every slot is busy the oldest is replaced.
    /// </summary>
    public sealed class GridRipples
    {
        /// <summary>The shader's array length.</summary>
        public const int Capacity = 4;

        public readonly Vector4[] A = new Vector4[Capacity];
        public readonly Vector4[] B = new Vector4[Capacity];

        /// <summary>Set when a ripple was started or ended since the arrays were last handed to the shader.</summary>
        public bool Dirty { get; private set; } = true;

        /// <summary>Ripples started so far (read by tests).</summary>
        public int StartedCount { get; private set; }

        /// <summary>Starts a ripple and returns the slot it uses.</summary>
        public int Start(Vector2 centreCells, float startTime, float reachCells, float strength, float seconds, float widthCells, float now)
        {
            int slot = ChooseSlot(now);
            A[slot] = new Vector4(centreCells.x, centreCells.y, startTime, reachCells);
            B[slot] = new Vector4(strength, Mathf.Max(seconds, 0.0001f), widthCells, 0f);
            Dirty = true;
            StartedCount++;
            return slot;
        }

        /// <summary>The free slot (finished or never used), or else the one that started first.</summary>
        public int ChooseSlot(float now)
        {
            int oldest = 0;
            for (int i = 0; i < Capacity; i++)
            {
                if (!IsActive(i, now))
                    return i;
                if (A[i].z < A[oldest].z)
                    oldest = i;
            }
            return oldest;
        }

        /// <summary>Whether the slot's ripple has not finished yet (one that has not started counts).</summary>
        public bool IsActive(int slot, float now) => B[slot].x > 0f && now < A[slot].z + B[slot].y;

        /// <summary>How many ripples are running or waiting to start.</summary>
        public int ActiveCount(float now)
        {
            int count = 0;
            for (int i = 0; i < Capacity; i++)
                if (IsActive(i, now)) count++;
            return count;
        }

        /// <summary>Whether a ripple centred on this cell (in cells, as the grid's cell index) is active.</summary>
        public bool IsActiveAtCell(Vector2Int cell, float now)
        {
            var centre = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
            for (int i = 0; i < Capacity; i++)
                if (IsActive(i, now) && Mathf.Approximately(A[i].x, centre.x) && Mathf.Approximately(A[i].y, centre.y))
                    return true;
            return false;
        }

        /// <summary>Empties every slot (a new game).</summary>
        public void Clear()
        {
            for (int i = 0; i < Capacity; i++)
            {
                A[i] = Vector4.zero;
                B[i] = Vector4.zero;
            }
            Dirty = true;
        }

        /// <summary>Marks the arrays as handed to the shader. When ripples have finished, zeroes them so the shader skips them.</summary>
        public void Consume(float now)
        {
            for (int i = 0; i < Capacity; i++)
            {
                if (B[i].x > 0f && !IsActive(i, now))
                {
                    A[i] = Vector4.zero;
                    B[i] = Vector4.zero;
                }
            }
            Dirty = false;
        }

        /// <summary>True when the shader still needs to be given the arrays: something changed, or a ripple is running (its slot may need clearing soon).</summary>
        public bool NeedsUpdate(float now)
        {
            if (Dirty) return true;
            for (int i = 0; i < Capacity; i++)
                if (B[i].x > 0f && !IsActive(i, now)) return true;
            return false;
        }
    }
}
