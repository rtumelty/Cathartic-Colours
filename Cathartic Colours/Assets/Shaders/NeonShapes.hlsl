// CC-018 (ADR-008): signed-distance helpers for a tile outline, shared by NeonIndicator (the look-dev
// candidates) and NeonPing (the game's indicator). The outline is a polygon in _Verts (the same points as
// TileOutlines, in a unit cell of -0.5..0.5), set per renderer by a MaterialPropertyBlock.
// The including shader must declare "float _VertCount;" (the number of points used) before this include,
// and must set gPixel (the pixel size in cell units) at the start of its fragment function.
#ifndef CC_NEON_SHAPES_INCLUDED
#define CC_NEON_SHAPES_INCLUDED

float4 _Verts[48];

// Signed distance to the outline polygon (negative inside), in the outline's own units.
float ShapeDistance(float2 p)
{
    int n = (int)_VertCount;
    float d = dot(p - _Verts[0].xy, p - _Verts[0].xy);
    float s = 1.0;
    for (int i = 0, j = n - 1; i < 48; j = i, i++)
    {
        if (i >= n) break;
        float2 vi = _Verts[i].xy, vj = _Verts[j].xy;
        float2 e = vj - vi, w = p - vi;
        float2 b = w - e * saturate(dot(w, e) / dot(e, e));
        d = min(d, dot(b, b));
        bool c1 = p.y >= vi.y, c2 = p.y < vj.y, c3 = e.x * w.y > e.y * w.x;
        if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
    }
    return s * sqrt(d);
}

// Distance to the tile shape drawn at 'scale' of the cell, in cell units (cell = -0.5..0.5).
float Shape(float2 cell, float scale) { return ShapeDistance(cell / scale) * scale; }

// Pixel size in cell units, worked out once in Frag before any branch: screen-space derivatives inside
// branches are undefined on some GPUs (it drew the dashes as a sunburst on the S23's Adreno).
static float gPixel;

float Line(float d, float w)
{
    float aa = gPixel;
    float core = 1.0 - smoothstep(w - aa, w + aa, d);
    return core + exp(-max(d - w, 0.0) / w) * 0.3;
}

float Fill(float d)
{
    float aa = gPixel;
    return 1.0 - smoothstep(-aa, aa, d);
}

#endif
