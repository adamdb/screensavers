namespace Savers
{
    /// <summary>GLSL 3.30 sources for the river tank's scenery: sand, wood, leaves and roots.</summary>
    internal static class RiverShaders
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
    float ao = vColor.a, gloss = 0.3, spec = 0.1, wrap = 0.1;
    vec3 extra = vec3(0.0);
    float dist = length(uCamPos - vPos);
    if (uMaterial == 0)
    {
        // Fine river sand, a little lumpy, with darker and paler grains.
        float grain = vnoise(vPos * 300.0);
        float fade = 1.0 - smoothstep(1.5, 5.0, dist);
        float lumps = fbm(vec3(vPos.xz * 6.0, 2.0));
        n = bump(n, vPos, lumps * 0.002 + grain * 0.0004 * fade);
        albedo *= 0.86 + 0.22 * grain * fade;
        albedo = mix(albedo, albedo * vec3(0.5, 0.45, 0.4), smoothstep(0.7, 0.85, vnoise(vPos * 110.0 + 4.0)) * fade);
        albedo = mix(albedo, vec3(0.86, 0.8, 0.7), smoothstep(0.8, 0.92, vnoise(vPos * 80.0 + 9.0)) * 0.4 * fade);
        gloss = 0.25; spec = 0.05; gCaustic = 0.6; gCausticBlur = 0.4;
    }
    else if (uMaterial == 1)
    {
        // Waterlogged wood: grain along the branch, cracks, a film of algae on top.
        float along = vLocal.x, around = vLocal.y, id = vLocal.z;
        float grain = vnoise(vec3(along * 9.0, around * 70.0, id));
        float fine = vnoise(vec3(along * 40.0, around * 260.0, id + 3.0));
        float crack = smoothstep(0.06, 0.0, abs(vnoise(vec3(along * 3.0, around * 22.0, id + 7.0)) - 0.5));
        n = bump(n, vPos, grain * 0.003 + fine * 0.0008 - crack * 0.002);
        albedo *= 0.72 + 0.45 * grain;
        albedo *= 1.0 - 0.5 * crack;
        float film = smoothstep(0.45, 0.95, n.y) * vnoise(vPos * 18.0);
        albedo = mix(albedo, vec3(0.12, 0.15, 0.05), film * 0.45);
        ao *= 0.8 + 0.2 * grain;
        gloss = 0.4; spec = 0.08; gCaustic = 0.7; gCausticBlur = 0.5;
    }
    else if (uMaterial == 2 || uMaterial == 4)
    {
        // Living leaves: a pale midrib, curving side veins, and light coming through.
        float u = vLocal.x, v = vLocal.y;
        float midrib = smoothstep(0.1, 0.0, abs(v)) * step(0.0, u);
        float veins = smoothstep(0.86, 1.0, sin((u * 22.0 - abs(v) * 5.0) * 3.14159)) * (1.0 - midrib) * step(0.0, u);
        float edge = smoothstep(0.75, 1.0, abs(v));
        albedo = mix(albedo, albedo * vec3(1.3, 1.25, 0.9) + 0.02, midrib * 0.55 + veins * 0.2);
        albedo *= 1.0 - 0.15 * edge;
        albedo *= 0.92 + 0.16 * vnoise(vec3(u * 14.0, v * 4.0, vLocal.z));
        n = bump(n, vPos, -(midrib * 0.6 + veins * 0.25) * 0.0015);
        gloss = 0.55; spec = 0.12; wrap = 0.35; gCaustic = 0.5; gCausticBlur = 0.6;
        float through = max(dot(-n, uSunDir), 0.0);
        float pass = 0.45;
        if (uMaterial == 4) { gloss = 0.2; spec = 0.03; pass = 0.15; ao *= 0.6; }    // the hairy floating fern, thicker
        extra = albedo * sunAt(vPos) * shadowAt(vPos, -n) * through * vec3(0.5, 0.6, 0.3) * pass / 0.45;
    }
    else if (uMaterial == 3)
    {
        // Fallen leaves, browned and softening.
        float u = vLocal.x, v = vLocal.y;
        float midrib = smoothstep(0.08, 0.0, abs(v));
        float veins = smoothstep(0.82, 1.0, sin((u * 16.0 - abs(v) * 5.0) * 3.14159)) * (1.0 - midrib);
        float rot = vnoise(vec3(u * 9.0, v * 9.0, vLocal.z));
        albedo *= 0.78 + 0.4 * rot;
        albedo = mix(albedo, albedo * 0.55, smoothstep(0.7, 0.98, abs(v)));
        albedo = mix(albedo, albedo * 1.35, midrib * 0.5 + veins * 0.2);
        n = bump(n, vPos, -(veins + midrib) * 0.0006);
        gloss = 0.35; spec = 0.05; wrap = 0.2; gCaustic = 0.85;
    }
    else
    {
        // Feathery roots of the floating ferns.
        float hair = vnoise(vPos * 420.0);
        albedo *= 0.75 + 0.5 * hair;
        wrap = 0.5; spec = 0.02; gCaustic = 0.4;
    }
    vec3 color = lit(albedo, n, vPos, gloss, spec, ao, wrap) + extra;
    outColor = vec4(fog(color, vPos), 1.0);
}
";
    }
}
