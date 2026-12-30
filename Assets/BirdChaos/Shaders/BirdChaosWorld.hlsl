#ifndef BIRDCHAOS_WORLD_INCLUDED
#define BIRDCHAOS_WORLD_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

CBUFFER_START(UnityPerMaterial)
    float _Wind;
    float _Detail;
CBUFFER_END

// Номера материалов совпадают с константами в MeshKit.cs (класс M)
#define MAT_PLAIN    0
#define MAT_PLASTER  1
#define MAT_BRICK    2
#define MAT_ASPHALT  3
#define MAT_PAVING   4
#define MAT_GRASS    5
#define MAT_WINDOW   6
#define MAT_PAINT    7
#define MAT_METAL    8
#define MAT_LEAF     9
#define MAT_FEATHER 10
#define MAT_WOOD    11
#define MAT_TILES   12
#define MAT_GLOW    13
#define MAT_PLUMAGE 14
#define MAT_FABRIC  15
#define MAT_STONE   16
#define MAT_GLASS   17

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 color      : COLOR;
    float2 uv         : TEXCOORD0;
    float4 data       : TEXCOORD1;   // x: материал, y: гладкость, z: доп. параметр, w: доп. параметр 2
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS   : TEXCOORD1;
    float4 color      : TEXCOORD2;
    float2 uv         : TEXCOORD3;
    nointerpolation float4 data : TEXCOORD4;
    half   fogFactor  : TEXCOORD5;
    half3  vertexSH   : TEXCOORD6;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

// ------------------------------------------------------------------ шум
float Hash21(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float Noise2(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x), f.y);
}

float Fbm(float2 p)
{
    float s = 0, a = 0.5;
    for (int i = 0; i < 4; i++) { s += a * Noise2(p); p = p * 2.03 + 17.7; a *= 0.5; }
    return s;
}

// ------------------------------------------------------------------ ветер (одинаков во всех проходах)
float3 ApplyWind(float3 ws, float4 data)
{
    int m = (int)(data.x + 0.5);
    if (m == MAT_LEAF || m == MAT_FABRIC)
    {
        float w = data.z * _Wind;
        float t = _Time.y;
        float gust = 0.6 + 0.4 * sin(t * 0.5 + ws.x * 0.05 + ws.z * 0.03);
        ws.x += sin(t * 1.3 + ws.x * 0.4 + ws.y * 0.5) * 0.10 * w * gust;
        ws.z += sin(t * 1.1 + ws.z * 0.5 + ws.y * 0.4) * 0.08 * w * gust;
        ws.y += sin(t * 3.7 + ws.x * 3.1 + ws.z * 2.7) * 0.03 * w;
    }
    return ws;
}

// Рельеф из высоты: наклоняет нормаль по экранным производным
float3 BumpNormal(float3 n, float3 p, float h)
{
    float3 dpdx = ddx(p), dpdy = ddy(p);
    float dhdx = ddx(h), dhdy = ddy(h);
    float3 r1 = cross(dpdy, n), r2 = cross(n, dpdx);
    float det = dot(dpdx, r1);
    float3 g = sign(det) * (dhdx * r1 + dhdy * r2);
    return normalize(abs(det) * n - g + 1e-9);
}

float LineMask(float x, float halfWidth, float aa)
{
    return 1.0 - smoothstep(halfWidth, halfWidth + aa, abs(x));
}

// Обрезка листа/пера по форме
void ShapeClip(int m, float2 uv)
{
    if (m == MAT_LEAF)
    {
        // форма листика: uv в -1..1
        float w = (1.0 - uv.y * uv.y) * (0.62 - 0.22 * uv.y);
        clip(w - abs(uv.x) + 0.02);
    }
}

struct Surf
{
    float3 albedo;
    float smooth;
    float metallic;
    float occlusion;
    float3 normal;
    float3 emission;
    float translucency;
};

Surf EvalSurface(Varyings i, float3 n, float3 v)
{
    Surf s;
    int m = (int)(i.data.x + 0.5);
    float3 p = i.positionWS;
    float2 uv = i.uv;
    float3 col = SRGBToLinear(saturate(i.color.rgb));
    s.albedo = col;
    s.smooth = i.data.y;
    s.metallic = 0;
    s.occlusion = i.color.a;
    s.normal = n;
    s.emission = 0;
    s.translucency = 0;

    float dist = distance(p, _WorldSpaceCameraPos);
    float nearFade = saturate(1.0 - dist / 45.0) * _Detail;
    float2 wuv = abs(n.y) > 0.6 ? p.xz : (abs(n.x) > abs(n.z) ? p.zy : p.xy);

    if (m == MAT_PLASTER || m == MAT_STONE)
    {
        float big = Fbm(wuv * 0.35);
        float fine = Noise2(wuv * 9.0);
        // потёки под карнизом и пыль внизу
        float streak = Noise2(float2(wuv.x * 2.2, wuv.y * 0.18));
        s.albedo *= lerp(0.86, 1.10, big) * lerp(0.93, 1.03, streak);
        s.albedo = lerp(s.albedo, s.albedo * float3(0.80, 0.77, 0.72), saturate(1.0 - p.y / 3.0) * 0.35 * big * 2.0);
        s.normal = BumpNormal(n, p, (fine * 0.004 + Noise2(wuv * 26.0) * 0.0015) * nearFade);
        if (m == MAT_STONE)
        {
            float2 b = uv / float2(0.9, 0.42);
            float row = floor(b.y);
            b.x += frac(row * 0.5) ;
            float2 f = frac(b), id = floor(b);
            float aaS = fwidth(b.y) + 0.01;
            float edge = max(smoothstep(0.5 - 0.03 - aaS, 0.5, abs(f.x - 0.5) ), smoothstep(0.5 - 0.05 - aaS, 0.5, abs(f.y - 0.5)));
            float k = saturate(1.0 - aaS * 2.0);
            s.albedo *= lerp(1, lerp(0.9, 1.08, Hash21(id)) * lerp(1, 0.62, edge), k);
            s.normal = BumpNormal(n, p, (-edge * 0.012 + fine * 0.006) * nearFade);
        }
    }
    else if (m == MAT_BRICK)
    {
        float2 b = uv / float2(0.26, 0.085);
        float row = floor(b.y);
        b.x += frac(row * 0.5);
        float2 f = frac(b), id = floor(b);
        float aa = fwidth(b.y);
        float k = saturate(1.3 - aa * 1.6);
        float ex = smoothstep(0.45 - aa * 0.5, 0.5, abs(f.x - 0.5));
        float ey = smoothstep(0.38 - aa * 0.5, 0.5, abs(f.y - 0.5));
        float mortar = saturate(max(ex, ey));
        float tone = lerp(0.72, 1.22, Hash21(id));
        float3 brick = s.albedo * tone * lerp(0.88, 1.1, Fbm(wuv * 0.5));
        float3 mcol = lerp(s.albedo, float3(0.55, 0.52, 0.47), 0.65);
        s.albedo = lerp(s.albedo * 1.02 * lerp(0.9, 1.1, Fbm(wuv * 0.5)), lerp(brick, mcol, mortar), k);
        s.normal = BumpNormal(n, p, -mortar * 0.008 * nearFade * k);
    }
    else if (m == MAT_ASPHALT)
    {
        float big = Fbm(p.xz * 0.12);
        float mid = Fbm(p.xz * 1.1 + 5.0);
        float grain = Noise2(p.xz * 34.0);
        float grain2 = Noise2(p.xz * 71.0);
        s.albedo *= lerp(0.78, 1.18, big) * lerp(0.9, 1.08, mid);
        s.albedo *= lerp(1.0, lerp(0.75, 1.3, grain * 0.6 + grain2 * 0.4), nearFade);
        // заплатки и трещины
        float patch1 = smoothstep(0.66, 0.67, Noise2(floor(p.xz / 3.5) * 1.7 + 3.0) );
        s.albedo *= lerp(1.0, 0.84, patch1 * 0.6);
        float crack = abs(Noise2(p.xz * 0.55 + Fbm(p.xz * 1.3) * 1.4) - 0.5);
        float cr = (1.0 - smoothstep(0.004, 0.014, crack)) * step(0.45, Noise2(p.xz * 0.16 + 9.0));
        s.albedo *= lerp(1.0, 0.55, cr * saturate(1.0 - dist / 60.0));
        s.smooth = lerp(0.16, 0.34, big);
        s.normal = BumpNormal(n, p, (grain * 0.004 - cr * 0.008) * nearFade);
    }
    else if (m == MAT_PAVING)
    {
        float2 b = p.xz / 0.6;
        float2 f = frac(b), id = floor(b);
        float aa = max(fwidth(b.x), fwidth(b.y));
        float k = saturate(1.2 - aa * 2.2);
        float edge = saturate(max(smoothstep(0.47 - aa, 0.5, abs(f.x - 0.5)), smoothstep(0.47 - aa, 0.5, abs(f.y - 0.5))));
        s.albedo *= lerp(0.88, 1.08, Fbm(p.xz * 0.4));
        s.albedo *= lerp(1.0, lerp(0.90, 1.07, Hash21(id)) * lerp(1.0, 0.62, edge), k);
        s.albedo *= lerp(1.0, lerp(0.92, 1.08, Noise2(p.xz * 30.0)), nearFade);
        s.normal = BumpNormal(n, p, -edge * 0.007 * nearFade * k);
    }
    else if (m == MAT_GRASS)
    {
        float big = Fbm(p.xz * 0.22);
        float mid = Noise2(p.xz * 2.2);
        float2 gw = p.xz + 0.35 * (float2(Noise2(p.xz * 1.7), Noise2(p.zx * 1.9 + 7.0)) - 0.5);
        float2 ga = float2(gw.x * 0.83 + gw.y * 0.56, gw.y * 0.83 - gw.x * 0.56), gb = float2(gw.x * 0.34 - gw.y * 0.94, gw.y * 0.34 + gw.x * 0.94);
        float blades = Noise2(ga * float2(31.0, 9.0)) * 0.5 + Noise2(gb * float2(27.0, 8.0) + 3.0) * 0.5;
        s.albedo *= lerp(0.68, 1.28, big) * lerp(0.9, 1.1, mid);
        s.albedo = lerp(s.albedo, s.albedo * float3(1.25, 1.12, 0.72), smoothstep(0.5, 0.75, big) * 0.6);
        s.albedo *= lerp(1.0, lerp(0.62, 1.35, blades), saturate(1.0 - dist / 30.0));
        s.normal = BumpNormal(n, p, blades * 0.010 * nearFade);
        s.smooth = 0.12;
    }
    else if (m == MAT_WINDOW)
    {
        // uv 0..1 по проёму; data.z — случайное число окна
        float seed = i.data.z;
        float3 room = lerp(float3(0.030, 0.040, 0.055), float3(0.085, 0.075, 0.065), frac(seed * 7.13));
        room *= lerp(0.7, 1.5, uv.y);
        // занавески
        float drape = frac(seed * 3.77);
        float cw = drape < 0.35 ? 0.0 : lerp(0.14, 0.36, frac(seed * 11.3));
        float side = min(uv.x, 1.0 - uv.x);
        float curtain = 1.0 - smoothstep(cw - 0.015, cw, side + 0.02 * sin(uv.y * 5.0));
        float fold = 0.75 + 0.25 * sin(uv.x * 90.0);
        float3 ccol = lerp(float3(0.62, 0.58, 0.50), float3(0.50, 0.30, 0.24), step(0.72, frac(seed * 5.31)));
        room = lerp(room, ccol * fold * 0.62, curtain * step(0.01, cw));
        // жалюзи/штора сверху
        float blind = frac(seed * 9.7) > 0.7 ? step(1.0 - frac(seed * 2.9) * 0.6, uv.y) : 0.0;
        room = lerp(room, float3(0.55, 0.52, 0.45) * (0.8 + 0.2 * step(0.5, frac(uv.y * 16.0))), blind);
        s.albedo = room * 0.8;
        s.smooth = 0.93;
        float fres = pow(1.0 - saturate(dot(n, v)), 3.0);
        s.metallic = 0.0;
        // отражение неба, чтобы стекло «жило» и днём
        float3 r = reflect(-v, n + (Hash21(float2(seed * 91.0, 3.1)) - 0.5) * 0.05);
        float3 env = GlossyEnvironmentReflection(half3(r), half(0.08), half(1.0));
        s.emission = env * lerp(0.20, 0.75, fres) * lerp(1.0, 0.55, curtain);
        s.emission += i.data.w * float3(1.0, 0.66, 0.30) * 0.55 * (0.6 + 0.4 * uv.y);
    }
    else if (m == MAT_GLASS)
    {
        float3 r = reflect(-v, n);
        float fres = pow(1.0 - saturate(dot(n, v)), 4.0);
        s.emission = GlossyEnvironmentReflection(half3(r), half(0.05), half(1.0)) * lerp(0.16, 0.8, fres);
        s.smooth = 0.95;
    }
    else if (m == MAT_PAINT)
    {
        float3 r = reflect(-v, n);
        float fres = 0.04 + 0.96 * pow(1.0 - saturate(dot(n, v)), 5.0);
        s.emission = GlossyEnvironmentReflection(half3(r), half(0.12), half(1.0)) * fres * 0.9;
        // пыль у порогов
        s.albedo = lerp(s.albedo, float3(0.20, 0.18, 0.15), saturate(0.55 - p.y) * 0.45);
    }
    else if (m == MAT_METAL)
    {
        s.metallic = 0.85;
        s.albedo *= lerp(0.85, 1.1, Noise2(wuv * 5.0));
    }
    else if (m == MAT_LEAF)
    {
        float r = Hash21(floor(i.data.w * 97.0) + float2(1.3, 7.7));
        s.albedo *= lerp(0.75, 1.25, r) * lerp(0.82, 1.12, uv.y * 0.5 + 0.5);
        s.albedo = lerp(s.albedo, s.albedo * float3(1.35, 1.1, 0.6), step(0.86, r));
        s.albedo *= 1.0 - 0.25 * LineMask(uv.x, 0.03, 0.05);
        if (dot(uv, uv) < 1e-6) // сердцевина кроны: пятна листвы вместо гладкого шара
        {
            float3 q = p * 7.0;
            float cells = Noise2(q.xy + q.z * 1.7) * 0.5 + Noise2(q.zy * 1.9 + q.x) * 0.5;
            s.albedo = col * lerp(0.38, 1.25, smoothstep(0.30, 0.68, cells));
            s.occlusion *= 0.75;
        }
        s.translucency = 0.55;
        s.smooth = 0.28;
    }
    else if (m == MAT_FEATHER)
    {
        // uv.x: -1..1 поперёк опахала, uv.y: 0..1 вдоль стержня
        float fadeF = saturate(1.4 - fwidth(uv.y) * 90.0);
        float barbs = sin((uv.y * 26.0 - abs(uv.x) * 4.0) * 6.2831);
        s.albedo *= 1.0 + barbs * 0.035 * fadeF;
        s.albedo *= lerp(1.0, 0.80, smoothstep(0.72, 1.0, abs(uv.x)) );
        s.albedo = lerp(s.albedo, s.albedo * 0.7 + 0.12, LineMask(uv.x, 0.035, 0.05) * 0.7);
                s.translucency = 0.35;
        s.smooth = 0.30;
    }
    else if (m == MAT_PLUMAGE)
    {
        // мелкие чешуйки оперения: uv.x вокруг тела, uv.y вдоль (в «перьях»)
        float2 b = uv;
        float row = floor(b.y);
        b.x += frac(row * 0.5);
        float2 f = frac(b) - float2(0.5, 0.0);
        float tip = f.y - 0.74 + f.x * f.x * 1.7;
        float aa = fwidth(uv.y) * 1.5 + 0.03;
        float k = saturate(1.5 - aa * 3.0) * i.data.z;
        // мягкая тень под кончиком каждого пёрышка
        float under = smoothstep(0.0, aa, tip) * (1.0 - smoothstep(0.02, 0.34, tip));
        float edge = smoothstep(-0.22, -0.02, tip) * (1.0 - smoothstep(0.0, aa, tip));
        s.albedo *= 1.0 - under * 0.10 * k;
        s.albedo *= 1.0 + edge * 0.05 * k;
        float rim = pow(1.0 - saturate(dot(n, v)), 3.0);
        s.emission = s.albedo * rim * 0.10;
        s.smooth = 0.22;
    }
    else if (m == MAT_WOOD)
    {
        float plank = floor(uv.y / 0.16);
        float g = Noise2(float2(uv.x * 1.6 + plank * 7.0, uv.y * 42.0));
        float aa = fwidth(uv.y / 0.16);
        float gap = smoothstep(0.44 - aa, 0.5, abs(frac(uv.y / 0.16) - 0.5)) * saturate(1.0 - aa * 2.0);
        s.albedo *= lerp(0.78, 1.18, g) * lerp(0.88, 1.1, Hash21(float2(plank, 3.0)));
        s.albedo *= lerp(1.0, 0.45, gap * i.data.z);
        s.normal = BumpNormal(n, p, (g * 0.003 - gap * 0.006 * i.data.z) * nearFade);
    }
    else if (m == MAT_TILES)
    {
        // черепица: полукруглые ряды
        float2 b = uv / float2(0.34, 0.42);
        float row = floor(b.y);
        b.x += frac(row * 0.5);
        float2 f = frac(b), id = floor(b);
        float aa = fwidth(b.y);
        float k = saturate(1.3 - aa * 1.4);
        float round1 = 1.0 - pow(abs(f.x - 0.5) * 2.0, 2.0);
        float shade = lerp(0.62, 1.08, saturate(f.y * 1.4)) * lerp(0.78, 1.05, round1);
        s.albedo *= lerp(0.9, lerp(0.80, 1.18, Hash21(id)) * shade, k) * lerp(0.88, 1.1, Fbm(p.xz * 0.6));
        s.normal = BumpNormal(n, p, (round1 * 0.03 + f.y * -0.02) * nearFade * k);
    }
    else if (m == MAT_GLOW)
    {
        s.emission = s.albedo * i.data.z;
    }
    else if (m == MAT_FABRIC)
    {
        s.albedo *= lerp(0.93, 1.05, Noise2(uv * 3.0));
        s.translucency = 0.45;
        s.smooth = 0.12;
    }
    else
    {
        s.albedo *= lerp(0.94, 1.05, Noise2(wuv * 3.0 + p.y));
    }
    return s;
}

#endif
