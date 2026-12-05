namespace Savers
{
    /// <summary>GLSL 3.30 sources for the reef's own scenery: sand, rock, corals and the anemone.</summary>
    internal static class ReefShaders
    {
        const string Head = TankShaders.Head, Util = TankShaders.Util, Water = TankShaders.Water;

        public const string StaticFragment = Head + Util + Water + @"
in vec3 vPos;
in vec3 vNormal;
in vec4 vColor;
in vec3 vLocal;
uniform int uMaterial;
uniform float uGlow;
out vec4 outColor;
void main()
{
    vec3 n = normalize(vNormal);
    if (!gl_FrontFacing) n = -n;
    vec3 albedo = vColor.rgb;
    float ao = vColor.a, gloss = 0.3, spec = 0.12, wrap = 0.1;
    vec3 emit = vec3(0.0);
    float dist = length(uCamPos - vPos);
    if (uMaterial == 0)
    {
        // Sand: wind-ripple bands, fine grain, a few darker grains.
        float warp = fbm(vec3(vPos.xz * 2.5, 1.0)) * 7.0;
        float ripple = sin(dot(vPos.xz, vec2(0.83, 0.55)) * 60.0 + warp);
        float grain = vnoise(vPos * 260.0);
        float fade = 1.0 - smoothstep(1.5, 5.0, dist);
        n = bump(n, vPos, (ripple * 0.0016 + grain * 0.0005 * fade));
        albedo *= 0.9 + 0.18 * grain * fade;
        float speck = vnoise(vPos * 95.0 + 4.0);
        albedo = mix(albedo, albedo * vec3(0.62, 0.55, 0.5), smoothstep(0.72, 0.86, speck) * fade);
        albedo = mix(albedo, vec3(0.9, 0.88, 0.84), smoothstep(0.78, 0.9, vnoise(vPos * 70.0 + 9.0)) * 0.5 * fade);
        ao *= 0.85 + 0.15 * ripple * 0.5 + 0.075;
        gloss = 0.3; spec = 0.08;
    }
    else if (uMaterial == 1)
    {
        // Live rock: porous and lumpy.
        float big = fbm(vPos * 14.0);
        float pores = vnoise(vPos * 90.0);
        float pits = smoothstep(0.62, 0.8, vnoise(vPos * 38.0 + 3.0));
        n = bump(n, vPos, big * 0.009 + pores * 0.0012);
        gCaustic = 0.45; gCausticBlur = 1.2;
        albedo *= 0.72 + 0.5 * big;
        albedo *= 0.88 + 0.2 * pores;
        albedo *= 1.0 - 0.15 * pits;
        ao *= (0.6 + 0.4 * smoothstep(0.2, 0.7, big)) * (1.0 - 0.2 * pits);
        gloss = 0.15; spec = 0.03;
    }
    else if (uMaterial == 2)
    {
        // Acropora: rough with tiny raised corallites; fluoresces under blue light.
        float corallite = vnoise(vPos * 180.0);
        n = bump(n, vPos, corallite * 0.0016);
        albedo *= 0.85 + 0.3 * corallite;
        emit = vColor.rgb * uGlow * (0.4 + 0.6 * corallite) * 0.12;
        gloss = 0.35; spec = 0.15; wrap = 0.3;
    }
    else if (uMaterial == 3)
    {
        // Platygyra: long meandering valleys between ridges.
        vec3 q = vLocal * 2.4;
        float field = (vnoise(q) + 0.5 * vnoise(q * 2.1 + 5.0)) * 120.0;
        float fade = 1.0 - smoothstep(1.2, 2.6, fwidth(field));
        float ridge = mix(0.55, smoothstep(-0.6, 0.6, sin(field)), fade);
        gCaustic = 0.6; gCausticBlur = 0.8;
        n = bump(n, vPos, ridge * 0.0025);
        albedo = mix(vec3(0.06, 0.09, 0.035), albedo, ridge);
        emit = vColor.rgb * uGlow * ridge * 0.06;
        ao *= 0.55 + 0.45 * ridge;
        gloss = 0.45; spec = 0.2;
    }
    else if (uMaterial == 4)
    {
        // Sea fan: dotted with white polyps.
        float polyp = smoothstep(0.7, 0.85, vnoise(vPos * 400.0));
        albedo = mix(albedo, vec3(0.9, 0.85, 0.8), polyp * 0.6);
        emit = albedo * uGlow * 0.08;
        wrap = 0.6; spec = 0.05;
    }
    else
    {
        // Anemone column and disc: soft, slightly translucent.
        float stripe = 0.5 + 0.5 * sin(atan(vLocal.z, vLocal.x) * 28.0);
        albedo *= 0.85 + 0.25 * stripe;
        emit = vColor.rgb * uGlow * 0.15;
        wrap = 0.5; spec = 0.3; gloss = 0.55;
    }
    vec3 color = lit(albedo, n, vPos, gloss, spec, ao, wrap) + emit;
    outColor = vec4(fog(color, vPos), 1.0);
}
";

        // ------------------------------------------------------------- anemone

        public const string TentacleVertex = Head + @"
layout(location = 0) in vec3 aPos;
layout(location = 1) in vec3 aNormal;
layout(location = 2) in vec4 aColor;
layout(location = 3) in vec3 aLocal;
layout(location = 4) in vec3 iBase;
layout(location = 5) in vec3 iDir;
layout(location = 6) in vec4 iShape;   // length, radius, phase, tint
uniform mat4 uViewProj;
uniform float uTime;
out vec3 vPos;
out vec3 vNormal;
out vec4 vColor;
out vec3 vLocal;
void main()
{
    vec3 axis = normalize(iDir);
    vec3 side = normalize(cross(axis, abs(axis.y) < 0.95 ? vec3(0, 1, 0) : vec3(1, 0, 0)));
    vec3 other = cross(axis, side);
    float h = min(aPos.y, 1.0);
    float cap = max(aPos.y - 1.0, 0.0);   // the rounded tip, measured in radii
    // Tentacles stream in a slow current and writhe a little each on its own.
    float t = uTime + iShape.z;
    vec3 current = vec3(0.55 + 0.25 * sin(uTime * 0.31), -0.15, 0.25 * sin(uTime * 0.23 + 1.0));
    vec3 writhe = side * sin(t * 1.3) * 0.25 + other * cos(t * 1.1) * 0.25;
    vec3 bend = (current * 0.35 + writhe) * h * h;
    vec3 tipDir = normalize(axis + (current * 0.7 + writhe * 2.0) * h);
    vec3 centre = iBase + (axis * h + bend) * iShape.x + tipDir * cap * iShape.y;
    vec3 p = centre + (side * aPos.x + other * aPos.z) * iShape.y;
    vec3 n = normalize(side * aNormal.x + other * aNormal.z + axis * aNormal.y);
    vPos = p;
    vNormal = n;
    vColor = vec4(mix(vec3(0.3, 0.15, 0.045), vec3(0.42, 0.25, 0.08), iShape.w), clamp(h, 0.0, 1.0));
    vLocal = vec3(h + cap * 0.12, iShape.w, 0.0);
    gl_Position = uViewProj * vec4(p, 1.0);
}
";

        public const string TentacleFragment = Head + Util + Water + @"
in vec3 vPos;
in vec3 vNormal;
in vec4 vColor;
in vec3 vLocal;
out vec4 outColor;
void main()
{
    vec3 n = normalize(vNormal);
    float h = vLocal.x;
    vec3 albedo = vColor.rgb;
    // Green fluorescent tips.
    vec3 tip = vec3(0.36, 0.46, 0.07);
    float tipMix = smoothstep(0.88, 1.08, h);
    albedo = mix(albedo * (0.75 + 0.25 * h), tip, tipMix);
    gCaustic = 0.6;
    vec3 color = lit(albedo, n, vPos, 0.6, 0.25, 0.4 + 0.6 * h, 0.3);
    color += vec3(0.1, 0.3, 0.06) * tipMix * 0.05;
    outColor = vec4(fog(color, vPos), 1.0);
}
";
    }
}
