// Toon shader for URP (the style locked in the art test, see docs/brief.md).
// Stepped main-light shading with tinted shadows, stepped pools from point lights (Forward+), a soft rim,
// emission, fog, a hard-edged glint for metal (_Specular: from the main light and every lantern, so metal catches the
// lamps it passes), and an inverted-hull outline. The outline pushes vertices along a SMOOTHED normal that
// ModelImportRules bakes into the mesh tangents, so faceted meshes still get a closed outline and skinned
// meshes keep it while animating. Meshes without baked tangents (e.g. Unity primitives) get no outline.
// _Dissolve (0..1, set per renderer with a MaterialPropertyBlock) eats the surface away in a noise pattern with a
// glowing edge, in every pass, so shadow, outline and depth vanish with it (a defeated Soured).
// _Cutaway (1 on architecture: set on import) opens a soft-edged hole in a surface that stands between the camera and
// the Apprentice (_CutawayCentre, set every frame by Cutaway.cs: xyz their chest, w the hole's radius), so walls,
// houses and floors never hide them. Only surfaces a metre or more nearer the camera than them, and above their feet.
Shader "MyGame/Toon"
{
    Properties
    {
        _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _BaseMap("Base Map (a painted texture: generated models; white for the rest)", 2D) = "white" {}
        _ShadowTint("Shadow Tint", Color) = (0.74, 0.71, 0.88, 1)
        _ShadeThreshold("Shade Threshold", Range(-1, 1)) = 0.05
        _ShadeSoftness("Shade Softness", Range(0.001, 0.5)) = 0.03
        _AmbientStrength("Ambient Strength", Range(0, 1)) = 0.5
        _RimColor("Rim Color", Color) = (0.8, 0.85, 1, 1)
        _RimStrength("Rim Strength", Range(0, 1)) = 0.12
        _Specular("Specular (metal)", Range(0, 2)) = 0
        _SpecularSize("Specular Size", Range(0.005, 0.5)) = 0.08
        [HDR] _EmissionColor("Emission", Color) = (0, 0, 0, 1)
        _OutlineColor("Outline Color", Color) = (0.07, 0.06, 0.09, 1)
        _OutlineWidth("Outline Width (px)", Range(0, 6)) = 1.6
        _Dissolve("Dissolve", Range(0, 1)) = 0
        [HDR] _DissolveEdgeColor("Dissolve Edge", Color) = (1.4, 3.0, 0.8, 1)
        _DissolveScale("Dissolve Noise Scale", Float) = 7
        _Cutaway("Cutaway (opens between camera and Apprentice)", Float) = 0
        _InTime("In time (never stilled: the Apprentice's)", Float) = 0
        _Breathe("Breathes (the Hold's living walls: how much)", Float) = 0
        _VertexColor("Vertex colour (the Hub's ground: painted on its vertices)", Float) = 0
        [Header(Patches (the Hold rock and walls tones in crisp patches))]
        _Mottle("Patches (0 none .. 1)", Range(0, 1)) = 0
        _MottleScale("Patch size (m)", Float) = 2.2
        _MottleRun("Run down walls (stretched upright: seeps)", Float) = 1
        _MottleDark("Dark tone (times the colour)", Color) = (0.8, 0.79, 0.84, 1)
        _MottleLight("Light tone (times the colour)", Color) = (1.2, 1.17, 1.15, 1)
        _MottleTint("Third tone (times the colour)", Color) = (0.92, 1.04, 1.0, 1)
        _MottleFoot("Wet foot (walls: darker at the floor)", Range(0, 1)) = 0
        _MottleFootY("Wet foot: the floor's height", Float) = 0.5
        [Header(Sludge (the Hold walls, something thick always running down them))]
        _Sludge("Sludge (0 none .. 1)", Range(0, 1)) = 0
        _SludgeColor("Sludge colour", Color) = (0.06, 0.05, 0.075, 1)
        _SludgeSpeed("Sludge speed (m/s)", Float) = 0.12
        _SludgeGloss("Sludge gloss", Range(0, 2)) = 1
        _SludgeAmount("Sludge: how much of the wall (0..1)", Range(0, 1)) = 0.4
        [Header(Painted wall (the Hold walls, a generated painting wrapped round them))]
        _WallMap("Painted wall", 2D) = "white" {}
        _WallMapScale("Painted wall: metres a tile (0 none)", Float) = 0
        _WallMapTint("Painted wall: tint", Color) = (1, 1, 1, 1)
        [Header(The Hold walls shaded, darker to their foot, a pale crest, a wet foot)]
        _WallShade("Darker toward the foot (0 none .. 1)", Range(0, 1)) = 0
        _WallShadeHeight("Over this height (m) from the floor", Float) = 2.5
        _Crest("Pale crest where it turns over (0 none .. 1)", Range(0, 1)) = 0
        _CrestColor("Crest colour", Color) = (0.42, 0.4, 0.46, 1)
        _CrestFrom("Crest: from this much facing up (0..1)", Range(0, 1)) = 0.45
        _CrestWidth("Crest: how far on (in facing up)", Range(0, 1)) = 0.15
        _TopDark("Its top, beyond the crest (times the colour)", Range(0, 1)) = 1
        _CrestAbove("Crest: only this high over the floor (m)", Float) = 0
        _FootGloss("Wet foot: its glints (0 none)", Range(0, 2)) = 0
        _BreathPulse("Its glow with the breath (0 steady .. 1 out between breaths)", Range(0, 1)) = 0.9
        [Header(Space (the Hold walls, a window onto the sky below, as above so below))]
        _Space("Space (0 none .. 1)", Range(0, 1)) = 0
        _SpaceDeep("Space: its deep", Color) = (0.008, 0.006, 0.02, 1)
        _SpaceNebulaA("Space: a nebula", Color) = (0.09, 0.03, 0.16, 1)
        _SpaceNebulaB("Space: another", Color) = (0.02, 0.09, 0.13, 1)
        _SpaceStars("Space: its stars' brightness", Float) = 1.6
        _SpaceStarScale("Space: how many stars (per radian)", Float) = 55
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _ShadowTint;
            half _ShadeThreshold;
            half _ShadeSoftness;
            half _AmbientStrength;
            half4 _RimColor;
            half _RimStrength;
            half _Specular;
            half _SpecularSize;
            half4 _EmissionColor;
            half4 _OutlineColor;
            float _OutlineWidth;
            half _Dissolve;
            half4 _DissolveEdgeColor;
            float _DissolveScale;
            half _Cutaway;
            half _InTime;
            half _Breathe;
            half _VertexColor;
            half _Mottle;
            float _MottleScale;
            float _MottleRun;
            half4 _MottleDark;
            half4 _MottleLight;
            half4 _MottleTint;
            half _MottleFoot;
            float _MottleFootY;
            half _Sludge;
            half4 _SludgeColor;
            float _SludgeSpeed;
            half _SludgeGloss;
            half _SludgeAmount;
            float _WallMapScale;
            half4 _WallMapTint;
            half _WallShade;
            float _WallShadeHeight;
            half _Crest;
            half4 _CrestColor;
            half _CrestFrom;
            half _CrestWidth;
            half _TopDark;
            float _CrestAbove;
            half _FootGloss;
            half _BreathPulse;
            half _Space;
            half4 _SpaceDeep;
            half4 _SpaceNebulaA;
            half4 _SpaceNebulaB;
            half _SpaceStars;
            float _SpaceStarScale;
            float4 _BaseMap_ST;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_WallMap); SAMPLER(sampler_WallMap);

        // The painted wall (_WallMap: the Hold's, hold_wall_texture): the painting laid on from the side the surface faces
        // most (x, z, or from above), blended where it turns, `_WallMapScale` metres a tile; it is the surface's colour.
        // (the user, 2026-12-04: "I want the walls to look distinct from the floor": painted, as the generated pieces are)
        half3 PaintedWall(float3 p, float3 normalWS)
        {
            float3 w = pow(abs(normalWS), 4.0);
            w /= max(w.x + w.y + w.z, 1e-4);
            float3 q = p / _WallMapScale;
            half3 tx = SAMPLE_TEXTURE2D(_WallMap, sampler_WallMap, float2(q.z, q.y)).rgb;
            half3 ty = SAMPLE_TEXTURE2D(_WallMap, sampler_WallMap, float2(q.x, q.z)).rgb;
            half3 tz = SAMPLE_TEXTURE2D(_WallMap, sampler_WallMap, float2(q.x, q.y)).rgb;
            return (tx * w.x + ty * w.y + tz * w.z) * _WallMapTint.rgb;
        }

        // The Hold's living walls (_Breathe: set on import for materials named "..._Breathe"): their surface moves along
        // its normal, a few centimetres, in every pass (so outline, shadow and depth move with it): the cave's slow
        // breath (_WallBreath, -1..1, set by LivingWalls in time with its sound), ripples running in towards the
        // Apprentice (_WallFocus: xyz where they are, w the ripples' phase), and a slow uneven stir. Elsewhere it's 0.
        float _WallBreath;
        float4 _WallFocus;

        float3 Breathed(float3 positionOS, float3 normalOS)
        {
            if (_Breathe <= 0.0)
                return positionOS;
            float3 p = TransformObjectToWorld(positionOS);
            float t = _Time.y;
            float stir = sin(p.x * 0.9 + p.y * 0.6 + t * 0.35) * sin(p.z * 0.8 - p.y * 0.5 + t * 0.27);
            float breath = _WallBreath * (0.055 + 0.03 * stir);
            float d = distance(p.xz, _WallFocus.xz);
            float ripple = sin(d * 1.3 + _WallFocus.w) * 0.025 * saturate(1.0 - d / 18.0);
            return positionOS + normalize(normalOS) * _Breathe * (breath + ripple + stir * 0.015);
        }

        // The Hall of the Last Hour with its time stopped (HallTime): what isn't in time is drained to grey, all of its
        // shading (its colour, the light on it, the fog), only its glow keeping its colour (the Soured's eyes green, a
        // lamp's glass). Set going again, the colour comes back in a wave out from its engine. Outside the Hall these
        // are all 0: no effect.
        half _HallStill;      // 0..1, everywhere
        half _HallHeld;       // 0..1: what's in time (the Apprentice) stopped too, a moment (the Hour's doing)
        float4 _HallWave;     // xyz the wave's centre, w its radius (colour back within it)
        half _HallWaveOn;
        half _HallWaveWidth;
        half4 _HallStillTint;
        float4 _HallPockets[4]; // xyz a pocket of time's centre, w its reach (TimePocket)
        half _HallPocketCount;

        half HallStillness(float3 positionWS)
        {
            half s = _HallStill;
            if (_HallWaveOn > 0.5)
            {
                float d = distance(positionWS.xz, _HallWave.xz);
                s = max(s, smoothstep(_HallWave.w - _HallWaveWidth, _HallWave.w, d));
            }
            // Pockets of time round machines set going (TimePocket): colour back within each, a storey up and down.
            for (int i = 0; i < 4; i++)
            {
                if (i >= (int)_HallPocketCount)
                    break;
                float4 p = _HallPockets[i];
                float r = distance(positionWS.xz, p.xz);
                half outside = max(smoothstep(p.w - 0.9, p.w, r), smoothstep(3.5, 4.0, abs(positionWS.y - p.y)));
                s = min(s, outside);
            }
            return s;
        }

        half _HallStillContrast; // (the grey a little harder: an old photograph)

        half3 Stilled(half3 colour, half still)
        {
            half l = dot(colour, half3(0.3, 0.59, 0.11));
            l = max(0.0, 0.18 + (l - 0.18) * _HallStillContrast);
            return lerp(colour, l * _HallStillTint.rgb, still);
        }

        float4 _CutawayCentre;

        float DissolveHash(float3 p)
        {
            p = frac(p * 0.3183099 + 0.1);
            p *= 17.0;
            return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
        }

        // Smooth 3D value noise in 0..1.
        float DissolveNoise(float3 x)
        {
            float3 i = floor(x);
            float3 f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(DissolveHash(i + float3(0, 0, 0)), DissolveHash(i + float3(1, 0, 0)), f.x),
                             lerp(DissolveHash(i + float3(0, 1, 0)), DissolveHash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(DissolveHash(i + float3(0, 0, 1)), DissolveHash(i + float3(1, 0, 1)), f.x),
                             lerp(DissolveHash(i + float3(0, 1, 1)), DissolveHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        // Discards dissolved fragments; returns 0..1 how close this fragment is to the burning edge.
        half DissolveClip(float3 positionWS)
        {
            if (_Dissolve <= 0.0)
                return 0.0;
            float n = DissolveNoise(positionWS * _DissolveScale) * 0.75 + DissolveNoise(positionWS * _DissolveScale * 3.1) * 0.25;
            clip(n - _Dissolve);
            return 1.0 - saturate((n - _Dissolve) / 0.08);
        }

        // Patches (the Hold's rock and walls, _Mottle): its colour in two more tones, darker and paler, and now and then a
        // third, in crisp-edged patches over the world (no drawn detail: the flat-toned look, in more than one tone; the
        // user, 2026-12-04: "add more detail to the floor and walls, in coloring... Keep it in the palette"). Up a wall the
        // patches run long (_MottleRun: seeps and stains), and its foot is darker (wet) along a wavering line.
        half PatchEdge(float n, float at)
        {
            float w = max(fwidth(n), 0.004);
            return smoothstep(at - w, at + w, n);
        }

        // Irregular cells (3D Voronoi): the nearest cell's own random value (x) and how far from its edge (y).
        float2 PatchCells(float3 q)
        {
            float3 i = floor(q);
            float3 f = frac(q);
            float d1 = 8.0, d2 = 8.0, id = 0.0;
            for (int z = -1; z <= 1; z++)
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float3 g = float3(x, y, z);
                        float3 c = i + g;
                        float3 o = float3(DissolveHash(c), DissolveHash(c + 19.1), DissolveHash(c + 47.7));
                        float3 r = g + o * 0.9 - f;
                        float d = dot(r, r);
                        if (d < d1) { d2 = d1; d1 = d; id = DissolveHash(c + 7.3); }
                        else if (d < d2) d2 = d;
                    }
            return float2(id, sqrt(d2) - sqrt(d1));
        }

        half3 Mottled(half3 albedo, float3 p, float3 normalWS)
        {
            if (_Mottle <= 0.0)
                return albedo;
            half upright = 1.0 - saturate(abs(normalWS.y) * 1.4 - 0.2);
            // Plates of the rock, each one flat tone: most its own colour, some darker, some paler, a few the third tone.
            // (wandering, so no cell is a straight-sided tile; up a wall they run long, as seeps and strata)
            float3 q = p / _MottleScale;
            q.y /= lerp(1.0, _MottleRun, upright);
            q += (float3(DissolveNoise(q * 0.6), DissolveNoise(q * 0.6 + 31.0), DissolveNoise(q * 0.6 + 57.0)) - 0.5) * 1.1;
            float id = PatchCells(q).x;
            half3 k = id < 0.28 ? _MottleDark.rgb : id < 0.74 ? half3(1, 1, 1) : id < 0.9 ? _MottleLight.rgb : _MottleTint.rgb;
            // Broad stretches over that: damp and darker, or dry and paler, crisp-edged.
            float3 bq = p / (_MottleScale * 3.2);
            bq.y /= lerp(1.0, _MottleRun, upright);
            float n = DissolveNoise(bq) * 0.75 + DissolveNoise(bq * 2.6 + 13.1) * 0.25;
            k *= lerp(1.0, 0.82, 1.0 - PatchEdge(n, 0.34));
            k *= lerp(1.0, 1.12, PatchEdge(n, 0.7));
            half3 c = albedo * lerp(1.0, k, _Mottle);
            if (_MottleFoot > 0.0)
            {
                float footLine = _MottleFootY + 0.45 + 0.4 * DissolveNoise(float3(p.x, 0.0, p.z) * 0.9) + 0.25 * DissolveNoise(p * 2.3);
                half wet = (1.0 - PatchEdge(p.y, footLine)) * upright;
                c *= lerp(1.0, 0.72, wet * _MottleFoot);
            }
            return c;
        }

        // Sludge (the Hold's walls, _Sludge): something thick always running down them, slower than water (the user,
        // 2026-12-04: "make the walls flow like some sort of sludge is always running down it, like water but thicker").
        // Streams down every upright face (seen from the side it faces most: x or z), wandering as they go, darker than
        // the wall and wet: their surface bulges as it creeps down, so the lamps' glints slide down with it.
        // Returns the normal, bent by the bulges; `cover` 0..1 how much sludge here, `gloss` its shine.
        float SludgeStreams(float u, float y, float t, out float bulge)
        {
            float flow = y + t;                                              // (the pattern drawn at y + t: it moves down)
            float stretch = DissolveNoise(float3(u * 0.55, 3.1, 0.0));      // (where along the wall it runs thick)
            float wob = (DissolveNoise(float3(u * 0.7, flow * 0.3, 5.0)) - 0.5) * 0.7;
            float streak = DissolveNoise(float3((u + wob) * 4.5, flow * 0.11, 11.0)) * 0.7
                         + DissolveNoise(float3((u + wob) * 9.0, flow * 0.3, 23.0)) * 0.3;
            float lump = frac(DissolveHash(float3(floor((u + wob) * 4.5), 1.0, 2.0)) * 7.0);
            bulge = sin(flow * 7.0 + lump * 6.2831);
            return streak * 0.7 + stretch * 0.45;
        }

        float3 Sludged(float3 p, float3 normalWS, out half cover, out half gloss, out half bead)
        {
            cover = 0.0;
            gloss = 0.0;
            bead = 0.0;
            half upright = 1.0 - saturate(abs(normalWS.y) * 1.6 - 0.3);
            if (upright <= 0.0)
                return normalWS;
            float t = _Time.y * _SludgeSpeed;
            float wx = pow(abs(normalWS.x), 4.0), wz = pow(abs(normalWS.z), 4.0);
            float bx, bz;
            float sx = SludgeStreams(p.z, p.y, t, bx);
            float sz = SludgeStreams(p.x + 41.0, p.y, t, bz);
            float sum = max(wx + wz, 1e-4);
            float s = (sx * wx + sz * wz) / sum;
            float bulge = (bx * wx + bz * wz) / sum;
            float at = lerp(0.95, 0.4, _SludgeAmount);
            float w = max(fwidth(s), 0.004);
            cover = smoothstep(at - w, at + w, s) * upright;
            float thick = saturate((s - at) / 0.18) * upright;
            gloss = cover * _SludgeGloss;
            // (its wet light: a pale bead on each lump's crest, creeping down with it, seen even far from any lamp)
            bead = thick * pow(saturate(bulge), 8.0);
            // (its surface: bulging out as each lump creeps down, so the light runs down it)
            return normalize(normalWS + float3(0.0, 1.0, 0.0) * bulge * 0.45 * thick);
        }

        // Space (_Space: the Hold's walls; the user, 2026-12-10: "the walls being stars, or space-like in nature", "As
        // above, so below"): not a picture on the wall but a window through it: what's drawn is the sky the camera would
        // see along that ray, far off, so it holds still while the wall moves past it. A deep, two faint nebulae, two
        // layers of stars twinkling slowly.
        half3 SpaceAt(float3 dir)
        {
            half3 c = _SpaceDeep.rgb;
            float n1 = DissolveNoise(dir * 2.6 + 7.1) * 0.7 + DissolveNoise(dir * 6.0 + 3.3) * 0.3;
            float n2 = DissolveNoise(dir * 3.4 + 19.0) * 0.7 + DissolveNoise(dir * 8.0 + 11.0) * 0.3;
            c += _SpaceNebulaA.rgb * smoothstep(0.48, 0.82, n1);
            c += _SpaceNebulaB.rgb * smoothstep(0.55, 0.88, n2);
            [unroll]
            for (int layer = 0; layer < 2; layer++)
            {
                float scale = _SpaceStarScale * (layer == 0 ? 1.0 : 2.3);
                float3 q = dir * scale;
                float3 cell = floor(q);
                float3 f = frac(q) - 0.5;
                float h = DissolveHash(cell + layer * 31.0);
                if (h > (layer == 0 ? 0.88 : 0.82))
                {
                    float3 off = (float3(DissolveHash(cell + 1.7), DissolveHash(cell + 5.3), DissolveHash(cell + 9.1)) - 0.5) * 0.5;
                    float d = length(f - off);
                    float size = (layer == 0 ? 0.13 : 0.08) * (0.6 + 0.8 * frac(h * 17.0));
                    float star = smoothstep(size, size * 0.25, d);
                    float twinkle = 0.65 + 0.35 * sin(_Time.y * (0.7 + 2.0 * frac(h * 7.0)) + h * 50.0);
                    half3 tint = lerp(half3(0.75, 0.82, 1.0), half3(1.0, 0.88, 0.95), frac(h * 23.0));
                    c += tint * star * twinkle * _SpaceStars * (layer == 0 ? 1.0 : 0.55);
                }
            }
            return c;
        }

        // Discards this fragment if it's architecture standing between the camera and the Apprentice. `grow` widens the
        // hole (the outline pass: its hull stands proud of the surface, so it's cut a little wider, leaving no scraps).
        void CutawayClip(float3 positionWS, float grow = 0.0)
        {
            if (_Cutaway < 0.5 || _CutawayCentre.w <= 0.0)
                return;
            float3 toCentre = _CutawayCentre.xyz - _WorldSpaceCameraPos;
            float reach = length(toCentre);
            float3 dir = toCentre / reach;
            float3 toPixel = positionWS - _WorldSpaceCameraPos;
            float along = dot(toPixel, dir);
            if (along > reach - 1.0 || positionWS.y < _CutawayCentre.y - 0.4)
                return; // behind them, beside them, or at their feet (the floor they stand on)
            float away = length(toPixel - dir * along);
            float n = DissolveNoise(positionWS * 1.6);
            clip(away - _CutawayCentre.w * (0.94 + 0.12 * n) - grow); // (a softly uneven edge, not a perfect circle)
        }
        ENDHLSL

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                half3 tint : TEXCOORD3;
                float2 uv : TEXCOORD4;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                VertexPositionInputs positions = GetVertexPositionInputs(Breathed(input.positionOS.xyz, input.normalOS));
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                output.tint = _VertexColor > 0.0 ? SRGBToLinear(input.color.rgb) : half3(1, 1, 1);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half edge = DissolveClip(input.positionWS);
                CutawayClip(input.positionWS);
                float3 normalWS = normalize(input.normalWS);
                half sludgeCover = 0.0, sludgeGloss = 0.0, sludgeBead = 0.0;
                if (_Sludge > 0.0)
                    normalWS = Sludged(input.positionWS, normalWS, sludgeCover, sludgeGloss, sludgeBead);
                // (a wall's wet foot glints: the same wavering line as Mottled's darkening)
                half wetFoot = 0.0;
                if (_FootGloss > 0.0)
                {
                    float3 pf = input.positionWS;
                    float footLine = _MottleFootY + 0.45 + 0.4 * DissolveNoise(float3(pf.x, 0.0, pf.z) * 0.9) + 0.25 * DissolveNoise(pf * 2.3);
                    half uprightF = 1.0 - saturate(abs(normalWS.y) * 1.4 - 0.2);
                    wetFoot = (1.0 - PatchEdge(pf.y, footLine)) * uprightF;
                }
                half spec = max(max(_Specular, sludgeGloss * _Sludge), wetFoot * _FootGloss);
                half specSize = _Specular > 0.0 ? _SpecularSize : 0.035; // (the sludge: small hard glints, not a sheet of light)
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));

                half ndotl = dot(normalWS, light.direction);
                half lit = smoothstep(_ShadeThreshold - _ShadeSoftness, _ShadeThreshold + _ShadeSoftness, ndotl);
                lit *= smoothstep(0.35, 0.65, light.shadowAttenuation); // shadows get the same hard edge

                half still = max(HallStillness(input.positionWS) * (1.0 - _InTime), _HallHeld * _InTime);
                half3 albedo = _BaseColor.rgb * input.tint * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                if (_WallMapScale > 0.0)
                    albedo = PaintedWall(input.positionWS, normalize(input.normalWS)) * input.tint;
                albedo = Mottled(albedo, input.positionWS, normalize(input.normalWS));
                // The Hold's walls (2026-12-04: told from the floor by value and edge, not detail): darker toward their
                // foot, and a pale crest where they turn over into the dark above, crisp-edged, as a drawn contour.
                if (_WallShade > 0.0)
                    albedo *= lerp(1.0 - _WallShade, 1.0, saturate((input.positionWS.y - _MottleFootY) / _WallShadeHeight));
                half crestBand = 0.0;
                if (_Crest > 0.0)
                {
                    // (a thin band where it turns over; beyond it, its top, dark: the mass it belongs to)
                    float up = normalize(input.normalWS).y;
                    half top = PatchEdge(up, _CrestFrom + _CrestWidth);
                    half band = PatchEdge(up, _CrestFrom) * (1.0 - top);
                    // (never down where it meets the floor: its foot's sloped faces aren't its top)
                    band *= PatchEdge(input.positionWS.y, _MottleFootY + _CrestAbove);
                    albedo = lerp(albedo, _CrestColor.rgb, band * _Crest);
                    crestBand = band * _Crest;
                    albedo *= lerp(1.0, _TopDark, top * _Crest);
                }
                albedo = lerp(albedo, _SludgeColor.rgb, sludgeCover * _Sludge);
                half3 direct = albedo * lerp(_ShadowTint.rgb, 1.0, lit) * light.color;
                half3 ambient = albedo * SampleSH(normalWS) * _AmbientStrength;
                half3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half rim = pow(1.0 - saturate(dot(normalWS, viewDir)), 4.0) * _RimStrength * lit;

                half3 color = direct + ambient + rim * _RimColor.rgb; // (its glow added at the end: kept in colour)
                color += sludgeBead * _Sludge * half3(0.035, 0.032, 0.045);
                // Metal: a hard-edged glint, tinted by the metal (gold glints gold), and a darker body between.
                half3 glintTint = lerp(albedo, 1.0, 0.45);
                half glintEdge = 1.0 - specSize;
                if (spec > 0.0)
                {
                    half nh = dot(normalWS, normalize(light.direction + viewDir));
                    color += glintTint * light.color * spec * lit * smoothstep(glintEdge - 0.01, glintEdge + 0.01, nh);
                    // (and a band from the sky above, so it reads as metal even away from any light)
                    color += albedo * spec * 0.3 * smoothstep(0.6, 0.66, normalWS.y * 0.5 + 0.5);
                }

            #if defined(_ADDITIONAL_LIGHTS)
                // Lantern light: a soft-edged pool rather than a smooth falloff, to match the stepped look.
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light lamp = GetAdditionalLight(lightIndex, input.positionWS, half4(1, 1, 1, 1));
                    half facing = smoothstep(0.0, 0.1, dot(normalWS, lamp.direction));
                    half atten = lamp.distanceAttenuation * lamp.shadowAttenuation;
                    half pool = smoothstep(0.03, 0.1, atten) * 0.55 + saturate(atten) * 0.45;
                    color += albedo * lamp.color * facing * pool;
                    if (spec > 0.0)
                    {
                        half lh = dot(normalWS, normalize(lamp.direction + viewDir));
                        color += glintTint * lamp.color * spec * saturate(atten * 2.0) * facing * smoothstep(glintEdge - 0.01, glintEdge + 0.01, lh);
                    }
                LIGHT_LOOP_END
            #endif

                // Its glow (and a dissolve's edge) kept apart: time stopped drains the rest, fog and all, to grey.
                // (a living wall's glow swells as it draws breath and fades as it lets it go)
                half3 emission = _EmissionColor.rgb * (_Breathe > 0.0 ? 1.0 - _BreathPulse * 0.5 * (1.0 - _WallBreath) : 1.0);
                // (the wall a window onto the sky below: all of it but its crest)
                if (_Space > 0.0)
                    color = lerp(color, SpaceAt(-GetWorldSpaceNormalizeViewDir(input.positionWS)), _Space * (1.0 - crestBand));
                half3 glow = lerp(emission, _DissolveEdgeColor.rgb, edge);
                color *= 1.0 - edge;
                half3 bare = MixFog(color, input.fogFactor);
                half3 glowing = MixFog(color + glow, input.fogFactor);
                return half4(Stilled(bare, still) + (glowing - bare), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float3 normalOS : NORMAL;
                float4 positionOS : POSITION;
                float4 tangentOS : TANGENT; // smoothed normal, baked on import
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD1;
                half fogFactor : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 breathed = Breathed(input.positionOS.xyz, input.normalOS);
                output.positionWS = TransformObjectToWorld(breathed);
                float4 positionCS = TransformObjectToHClip(breathed);
                float3 smoothNormal = input.tangentOS.xyz;
                if (dot(smoothNormal, smoothNormal) > 1e-6)
                {
                    float3 normalCS = TransformWorldToHClipDir(TransformObjectToWorldNormal(smoothNormal));
                    float2 dir = normalCS.xy;
                    float len = length(dir);
                    if (len > 1e-5)
                        positionCS.xy += (dir / len) * (2.0 / _ScreenParams.xy) * _OutlineWidth * positionCS.w;
                }
                output.positionCS = positionCS;
                output.fogFactor = ComputeFogFactor(positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                DissolveClip(input.positionWS);
                CutawayClip(input.positionWS, 0.12);
                return half4(MixFog(_OutlineColor.rgb, input.fogFactor), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(Breathed(input.positionOS.xyz, input.normalOS));
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirection = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirection = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                output.positionCS = positionCS;
                output.positionWS = positionWS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                DissolveClip(input.positionWS);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float3 normalOS : NORMAL;
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = TransformObjectToWorld(Breathed(input.positionOS.xyz, input.normalOS));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                DissolveClip(input.positionWS);
                CutawayClip(input.positionWS);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionWS = TransformObjectToWorld(Breathed(input.positionOS.xyz, input.normalOS));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                DissolveClip(input.positionWS);
                CutawayClip(input.positionWS);
                return half4(normalize(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}
