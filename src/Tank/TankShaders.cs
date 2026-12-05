namespace Savers
{
    /// <summary>GLSL 3.30 sources shared by every tank: water, light, fish and the passes after.</summary>
    internal static class TankShaders
    {
        public const string Head = "#version 330 core\n";

        // ------------------------------------------------------------ shared code

        /// <summary>Noise and bump mapping without tangents.</summary>
        public const string Util = @"
float hash12(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
float hash13(vec3 p) { return fract(sin(dot(p, vec3(12.9898, 78.233, 37.719))) * 43758.5453); }
float vnoise(vec3 p)
{
    vec3 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = mix(hash13(i), hash13(i + vec3(1, 0, 0)), f.x);
    float b = mix(hash13(i + vec3(0, 1, 0)), hash13(i + vec3(1, 1, 0)), f.x);
    float c = mix(hash13(i + vec3(0, 0, 1)), hash13(i + vec3(1, 0, 1)), f.x);
    float d = mix(hash13(i + vec3(0, 1, 1)), hash13(i + vec3(1, 1, 1)), f.x);
    return mix(mix(a, b, f.y), mix(c, d, f.y), f.z);
}
float fbm(vec3 p)
{
    float s = 0.0, a = 0.5;
    for (int i = 0; i < 4; i++) { s += a * vnoise(p); p = p * 2.03 + vec3(17.1, 3.7, 9.2); a *= 0.5; }
    return s;
}
// Tilts a normal by the screen-space slope of a height field (in world units).
vec3 bump(vec3 n, vec3 p, float h)
{
    vec3 dx = dFdx(p), dy = dFdy(p);
    vec3 r1 = cross(dy, n), r2 = cross(n, dx);
    float det = dot(dx, r1);
    vec3 grad = sign(det) * (dFdx(h) * r1 + dFdy(h) * r2);
    return normalize(abs(det) * n - grad);
}
";

        /// <summary>Light under water: sun through the surface, caustics, shadows, absorption.</summary>
        public const string Water = @"
uniform vec3 uCamPos;
uniform float uTime;
uniform vec3 uSunDir;
uniform vec3 uSunColor;
uniform float uSurface;
uniform vec3 uAbsorb;
uniform vec3 uDeep;
uniform vec3 uShallow;
uniform mat4 uShadowMat;
uniform vec2 uShadowTexel;
uniform sampler2DShadow uShadowMap;
uniform sampler2D uCaustics;
uniform float uCausticScale;
uniform vec2 uHaze;        // distance where murk sets in, and how thick it is

// How strongly caustics show on the surface being shaded (rough, dark surfaces less).
float gCaustic = 1.0, gCausticBlur = 0.0;

// What the water itself looks like along a direction, seen from height y.
vec3 water(vec3 dir, float y)
{
    float up = clamp(dir.y * 0.5 + 0.5, 0.0, 1.0);
    vec3 c = mix(uDeep, uShallow, smoothstep(0.25, 1.0, up));
    c += uShallow * 0.8 * pow(max(dot(dir, uSunDir), 0.0), 8.0);
    return c * (0.55 + 0.55 * clamp(y / uSurface, 0.0, 1.2));
}

// Seen through water: colours fade, red first, toward the colour of the water.
vec3 fog(vec3 color, vec3 p)
{
    vec3 d = p - uCamPos;
    float dist = length(d);
    vec3 t = exp(-uAbsorb * dist - max(dist - uHaze.x, 0.0) * uHaze.y);
    return color * t + water(d / max(dist, 1e-4), p.y) * (1.0 - t);
}

vec3 sunAt(vec3 p)
{
    float path = max(uSurface - p.y, 0.0) / max(uSunDir.y, 0.3);
    return uSunColor * exp(-uAbsorb * path * 0.6);
}

float shadowAt(vec3 p, vec3 n)
{
    vec4 s = uShadowMat * vec4(p + n * 0.004, 1.0);
    if (s.z >= 1.0) return 1.0;
    float sum = 0.0;
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
            sum += texture(uShadowMap, vec3(s.xy + vec2(x, y) * uShadowTexel * 1.4, s.z - 0.0012));
    return sum / 9.0;
}

// The rippled surface focuses sunlight into moving bright lines.
vec3 causticAt(vec3 p, float blur)
{
    float depth = max(uSurface - p.y, 0.0);
    vec2 q = (p.xz + uSunDir.xz / uSunDir.y * depth) * uCausticScale;
    return textureLod(uCaustics, q, blur + depth * 1.5).rgb;
}

vec3 ambientAt(vec3 n, float y)
{
    vec3 sky = uShallow * 1.7, ground = uDeep * 1.2 + vec3(0.012, 0.014, 0.012);
    return mix(ground, sky, n.y * 0.5 + 0.5) * (0.5 + 0.6 * clamp(y / uSurface, 0.0, 1.2));
}

// Diffuse + specular under the sun, ambient from the water, reflections of the water.
vec3 lit(vec3 albedo, vec3 n, vec3 p, float gloss, float spec, float ao, float wrap)
{
    vec3 v = normalize(uCamPos - p);
    float ndl = dot(n, uSunDir);
    float diffuse = clamp((ndl + wrap) / (1.0 + wrap), 0.0, 1.0);
    vec3 sun = sunAt(p) * shadowAt(p, n) * mix(vec3(1.0), causticAt(p, gCausticBlur), gCaustic);
    vec3 h = normalize(uSunDir + v);
    float power = exp2(gloss * 10.0 + 1.0);
    float s = pow(max(dot(n, h), 0.0), power) * (power + 8.0) / 25.0;
    float f = 0.04 + 0.96 * pow(1.0 - max(dot(n, v), 0.0), 5.0);
    vec3 color = albedo * (sun * diffuse + ambientAt(n, p.y) * ao);
    color += sun * s * spec * (0.3 + f) * max(ndl, 0.0);
    color += water(reflect(-v, n), p.y) * f * spec * ao * 0.8;
    return color;
}
";

        // ---------------------------------------------------------- static scenery

        public const string StaticVertex = Head + @"
layout(location = 0) in vec3 aPos;
layout(location = 1) in vec3 aNormal;
layout(location = 2) in vec4 aColor;
layout(location = 3) in vec3 aLocal;
uniform mat4 uViewProj;
uniform vec4 uSway;     // origin xyz, strength
uniform float uTime;
out vec3 vPos;
out vec3 vNormal;
out vec4 vColor;
out vec3 vLocal;
void main()
{
    vec3 p = aPos;
    if (uSway.w > 0.0)
    {
        float h = max(p.y - uSway.y, 0.0);
        p.z += uSway.w * h * h * sin(uTime * 0.7 + p.x * 3.0);
        p.x += uSway.w * 0.4 * h * h * sin(uTime * 0.5 + 1.3);
    }
    vPos = p;
    vNormal = aNormal;
    vColor = aColor;
    vLocal = aLocal;
    gl_Position = uViewProj * vec4(p, 1.0);
}
";

        // ------------------------------------------------------------------ fish

        /// <summary>The swimming wave, shared by body, fins and eyes.</summary>
        public const string FishVertex = Head + @"
layout(location = 0) in vec3 aPos;
layout(location = 1) in vec3 aNormal;
layout(location = 2) in vec4 aA;
layout(location = 3) in vec4 aB;
uniform mat4 uViewProj;
uniform mat4 uModel;
uniform vec4 uSwim;     // phase, amplitude, turn bend, fin phase
uniform float uWaves;
out vec3 vPos;
out vec3 vNormal;
out vec4 vA;
out vec4 vB;
void main()
{
    vec3 p = aPos;
    vec3 n = aNormal;
    // A travelling wave runs down the body, small at the head, strongest at the tail.
    float s = 0.5 - p.x;
    float env = 0.04 + 0.96 * s * s;
    float k = uWaves * 6.2831853;
    float phase = uSwim.x - k * s;
    float z = uSwim.y * env * sin(phase);
    float dzds = uSwim.y * (1.92 * s * sin(phase) - env * k * cos(phase));
    float dzdx = -dzds;
    // Turning bends the whole body into an arc.
    float d = p.x - 0.2;
    z += uSwim.z * d * d;
    dzdx += 2.0 * uSwim.z * d;
    // Paired fins row on their own beat.
    float flap = aB.w * aB.x;
    z += flap * 0.06 * sin(uSwim.w + aB.x * 1.5) * sign(aPos.z + 1e-4);
    p.z += z;
    float c = inversesqrt(1.0 + dzdx * dzdx), sn = dzdx * c;
    n = vec3(n.x * c - n.z * sn, n.y, n.x * sn + n.z * c);
    vec4 world = uModel * vec4(p, 1.0);
    vPos = world.xyz;
    vNormal = normalize(mat3(uModel) * n);
    vA = aA;
    vB = aB;
    gl_Position = uViewProj * world;
}
";

        public const string BodyFragment = Head + Util + Water + @"
in vec3 vPos;
in vec3 vNormal;
in vec4 vA;
uniform sampler2D uSkin;
uniform float uIridescence;
uniform float uScales;
uniform float uLength;
out vec4 outColor;
void main()
{
    vec2 uv = vA.xy;
    vec4 skin = texture(uSkin, uv);
    vec3 n = normalize(vNormal);
    // Overlapping scales, faded out where they would be smaller than a pixel.
    vec2 g = vec2(uv.x * uScales, uv.y * uScales * 0.42);
    g.x += 0.5 * mod(floor(g.y), 2.0);
    vec2 f = fract(g) - vec2(0.3, 0.5);
    float scale = smoothstep(0.62, 0.2, length(f * vec2(1.0, 1.2)));
    float detail = 1.0 - smoothstep(0.15, 0.45, fwidth(g.x));
    n = bump(n, vPos, scale * uLength * 0.0005 * detail);
    vec3 v = normalize(uCamPos - vPos);
    float ndv = max(dot(n, v), 0.0);
    vec3 albedo = skin.rgb * (1.0 - 0.05 * scale * detail);
    // Iridescent sheen at grazing angles.
    vec3 sheen = 0.5 + 0.5 * cos(6.2831853 * (ndv * 1.4 + vec3(0.0, 0.33, 0.67)));
    albedo = mix(albedo, sheen * dot(albedo, vec3(0.33)) * 1.6, uIridescence * skin.a * pow(1.0 - ndv, 1.5) * 0.7);
    gCaustic = 0.75;
    vec3 color = lit(albedo, n, vPos, 0.5 + 0.25 * skin.a, 0.25 + 0.25 * skin.a, 1.0, 0.25);
    // Light passing through the thin edges of the body.
    color += albedo * sunAt(vPos) * 0.08 * pow(1.0 - ndv, 2.0);
    outColor = vec4(fog(color, vPos), 1.0);
}
";

        public const string FinFragment = Head + Util + Water + @"
in vec3 vPos;
in vec3 vNormal;
in vec4 vA;     // colour, opacity
in vec4 vB;     // r (out from the base), t (along it), ray count, flap
out vec4 outColor;
void main()
{
    vec3 n = normalize(vNormal);
    vec3 v = normalize(uCamPos - vPos);
    if (dot(n, v) < 0.0) n = -n;
    float r = vB.x, t = vB.y;
    float ray = 1.0 - abs(fract(t * vB.z + 0.5) - 0.5) * 2.0;
    ray = pow(smoothstep(0.0, 1.0, ray), 5.0) * (1.0 - smoothstep(0.2, 0.6, fwidth(t * vB.z)));
    float edge = 1.0 - smoothstep(0.93, 1.0, r);
    float alpha = vA.a * edge;
    vec3 albedo = vA.rgb * (0.93 + 0.12 * ray);
    vec3 sun = sunAt(vPos) * shadowAt(vPos, n) * causticAt(vPos, 0.0);
    float front = max(dot(n, uSunDir), 0.0), back = max(-dot(n, uSunDir), 0.0);
    vec3 color = albedo * (sun * (front + back * 0.75) + ambientAt(n, vPos.y));
    vec3 h = normalize(uSunDir + v);
    color += sun * pow(max(dot(n, h), 0.0), 60.0) * 0.15;
    outColor = vec4(fog(color, vPos), clamp(alpha, 0.0, 1.0));
}
";

        public const string EyeFragment = Head + Util + Water + @"
in vec3 vPos;
in vec3 vNormal;
in vec4 vA;
uniform vec3 uIris;
uniform vec3 uRim;
out vec4 outColor;
void main()
{
    vec3 local = normalize(vA.xyz);
    float c = local.z;
    float angle = atan(local.y, local.x);
    vec3 iris = uIris * (0.8 + 0.3 * sin(angle * 23.0) * smoothstep(0.62, 0.8, c));
    vec3 albedo = mix(uRim, iris, smoothstep(0.42, 0.5, c));
    albedo = mix(albedo, vec3(0.004), smoothstep(0.84, 0.87, c));
    vec3 n = normalize(vNormal);
    vec3 color = lit(albedo, n, vPos, 0.97, 1.6, 1.0, 0.0);
    outColor = vec4(fog(color, vPos), 1.0);
}
";

        // ------------------------------------------------------ marine snow

        public const string SnowVertex = Head + @"
layout(location = 0) in vec2 aCorner;
layout(location = 1) in vec4 iSeed;
uniform mat4 uViewProj;
uniform vec3 uBoxMin;
uniform vec3 uBoxSize;
uniform vec3 uRight;
uniform vec3 uUp;
uniform float uTime;
out vec2 vCorner;
out vec3 vPos;
out float vSize;
void main()
{
    vec3 drift = vec3(uTime * 0.012 + 0.03 * sin(uTime * 0.21 + iSeed.w * 40.0),
                      -uTime * (0.003 + 0.004 * iSeed.w) + 0.015 * sin(uTime * 0.17 + iSeed.x * 30.0),
                      0.02 * cos(uTime * 0.13 + iSeed.y * 50.0));
    vec3 p = uBoxMin + fract(iSeed.xyz + drift / uBoxSize) * uBoxSize;
    float size = mix(0.0015, 0.005, iSeed.w * iSeed.w);
    vCorner = aCorner;
    vSize = size;
    vPos = p;
    gl_Position = uViewProj * vec4(p + (uRight * aCorner.x + uUp * aCorner.y) * size, 1.0);
}
";

        public const string SnowFragment = Head + Util + Water + @"
in vec2 vCorner;
in vec3 vPos;
in float vSize;
out vec4 outColor;
void main()
{
    float a = smoothstep(1.0, 0.2, length(vCorner));
    vec3 c = (sunAt(vPos) * 0.35 + ambientAt(vec3(0, 1, 0), vPos.y) * 0.8) * vec3(0.9, 0.95, 1.0);
    float dist = length(uCamPos - vPos);
    float fade = smoothstep(0.3, 0.8, dist) * exp(-dist * 0.35);
    outColor = vec4(c * a * fade * 0.5, 0.0);
}
";

        // ------------------------------------------------------------ depth only

        public const string DepthFragment = Head + @"
out vec4 outColor;
void main() { outColor = vec4(1.0); }
";

        // ----------------------------------------------------- full screen passes

        public const string ScreenVertex = Head + @"
out vec2 vUv;
void main()
{
    vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2);
    vUv = p;
    gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0);
}
";

        public const string BackgroundFragment = Head + Util + Water + @"
in vec2 vUv;
uniform mat4 uInvViewProj;
out vec4 outColor;
void main()
{
    vec4 a = uInvViewProj * vec4(vUv * 2.0 - 1.0, -1.0, 1.0);
    vec4 b = uInvViewProj * vec4(vUv * 2.0 - 1.0, 1.0, 1.0);
    vec3 dir = normalize(b.xyz / b.w - a.xyz / a.w);
    outColor = vec4(water(dir, uCamPos.y), 1.0);
}
";

        /// <summary>
        /// One tile of caustics: the edges of drifting cells, warped, two layers at
        /// different scales, with the colours slightly split as real caustics are.
        /// </summary>
        public const string CausticFragment = Head + @"
in vec2 vUv;
uniform float uTime;
out vec4 outColor;
vec2 h2(vec2 p) { return fract(sin(vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3)))) * 43758.5453); }
float cells(vec2 uv, float n, float t)
{
    vec2 p = uv * n;
    vec2 i = floor(p), f = fract(p);
    float d1 = 8.0, d2 = 8.0;
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
        {
            vec2 g = vec2(x, y);
            vec2 h = h2(mod(i + g, n));
            vec2 o = 0.5 + 0.4 * sin(t * (0.6 + 0.5 * h.yx) + 6.2831853 * h);
            vec2 r = g + o - f;
            float d = dot(r, r);
            if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) { d2 = d; }
        }
    return sqrt(d2) - sqrt(d1);
}
float layer(vec2 uv, float n, float t)
{
    vec2 w = uv + 0.03 * vec2(sin(6.2831853 * (uv.y * 2.0 + uv.x) + t * 0.7), sin(6.2831853 * (uv.x * 3.0 - uv.y) - t * 0.6));
    float e = cells(w, n, t);
    return pow(1.0 - smoothstep(0.0, 0.5, e), 4.0);
}
float caustic(vec2 uv)
{
    float a = layer(uv, 9.0, uTime * 0.8);
    float b = layer(uv + vec2(0.37, 0.61), 14.0, uTime * 1.05 + 7.0);
    return 0.28 + 1.2 * a + 0.9 * b + 2.2 * a * b;
}
void main()
{
    vec2 o = vec2(0.0018, 0.0012);
    outColor = vec4(caustic(vUv - o), caustic(vUv), caustic(vUv + o), 1.0);
}
";

        /// <summary>
        /// Light shafts: marches from the eye to the nearest surface, gathering sunlight
        /// scattered by the water wherever it is not shadowed. Blurred caustics make the
        /// shafts, since the light that focuses into them falls along the sun direction.
        /// </summary>
        public const string RaysFragment = Head + Util + Water + @"
in vec2 vUv;
uniform sampler2D uDepth;
uniform mat4 uInvViewProj;
uniform float uScatter;
out vec4 outColor;
void main()
{
    float depth = texture(uDepth, vUv).r;
    vec4 e = uInvViewProj * vec4(vUv * 2.0 - 1.0, depth * 2.0 - 1.0, 1.0);
    vec3 end = e.xyz / e.w;
    vec3 dir = end - uCamPos;
    float len = min(length(dir), 7.0);
    dir = normalize(dir);
    const int steps = 28;
    float stepLen = len / float(steps);
    float jitter = hash12(gl_FragCoord.xy + fract(uTime * 7.31) * 91.0);
    vec3 sum = vec3(0.0);
    for (int i = 0; i < steps; i++)
    {
        float t = (float(i) + jitter) * stepLen;
        vec3 q = uCamPos + dir * t;
        if (q.y > uSurface) continue;
        vec4 s = uShadowMat * vec4(q, 1.0);
        float lit = s.z >= 1.0 ? 1.0 : texture(uShadowMap, vec3(s.xy, s.z - 0.002));
        vec3 shaft = causticAt(q, 3.0);
        float streak = max(dot(shaft, vec3(0.33)) - 0.75, 0.0) * 1.6 + 0.035;
        sum += lit * streak * sunAt(q) * exp(-uAbsorb * t);
    }
    float mu = dot(dir, uSunDir);
    float g = 0.6;
    float phase = (1.0 - g * g) / pow(1.0 + g * g - 2.0 * g * mu, 1.5);
    outColor = vec4(sum * stepLen * phase * uScatter, 1.0);
}
";

        public const string DownFragment = Head + @"
in vec2 vUv;
uniform sampler2D uSource;
uniform vec2 uTexel;
uniform float uThreshold;
out vec4 outColor;
void main()
{
    vec3 c = texture(uSource, vUv + uTexel * vec2(-1, -1)).rgb + texture(uSource, vUv + uTexel * vec2(1, -1)).rgb
           + texture(uSource, vUv + uTexel * vec2(-1, 1)).rgb + texture(uSource, vUv + uTexel * vec2(1, 1)).rgb;
    c *= 0.25;
    if (uThreshold > 0.0) c = max(c - uThreshold, 0.0);
    outColor = vec4(c, 1.0);
}
";

        public const string UpFragment = Head + @"
in vec2 vUv;
uniform sampler2D uSource;
uniform vec2 uTexel;
out vec4 outColor;
void main()
{
    vec3 c = texture(uSource, vUv + uTexel * vec2(-1, -1)).rgb + texture(uSource, vUv + uTexel * vec2(1, -1)).rgb
           + texture(uSource, vUv + uTexel * vec2(-1, 1)).rgb + texture(uSource, vUv + uTexel * vec2(1, 1)).rgb;
    outColor = vec4(c * 0.25, 1.0);
}
";

        public const string CompositeFragment = Head + @"
in vec2 vUv;
uniform sampler2D uHdr;
uniform sampler2D uRays;
uniform sampler2D uBloom;
uniform vec2 uRayTexel;
uniform float uExposure;
uniform float uBloomAmount;
uniform float uTime;
out vec4 outColor;
float hash12(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
void main()
{
    vec3 c = texture(uHdr, vUv).rgb;
    vec3 rays = vec3(0.0);
    for (int y = -2; y <= 2; y++)
        for (int x = -2; x <= 2; x++)
            rays += texture(uRays, vUv + vec2(x, y) * uRayTexel).rgb;
    c += rays / 25.0;
    c += texture(uBloom, vUv).rgb * uBloomAmount;
    c *= uExposure;
    c = clamp((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 0.0, 1.0);
    vec2 q = vUv - 0.5;
    c *= 1.0 - 0.55 * dot(q, q);
    c = mix(c * 12.92, 1.055 * pow(c, vec3(1.0 / 2.4)) - 0.055, step(0.0031308, c));
    // A gentle S-curve and a touch of saturation, as a camera would add.
    c = mix(c, c * c * (3.0 - 2.0 * c), 0.35);
    c = mix(vec3(dot(c, vec3(0.2126, 0.7152, 0.0722))), c, 1.08);
    c += (hash12(gl_FragCoord.xy + fract(uTime) * 17.0) - 0.5) / 255.0;
    outColor = vec4(c, 1.0);
}
";
    }
}
