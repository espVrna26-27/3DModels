using System.Collections.Generic;
using UnityEngine;
using Mote = BlocVFX.BlocLayer.Mote;

namespace BlocVFX
{
    public enum EffectKind
    {
        Fum, Foc, ExplosioGas, FocSuau, FocIntens, FumTurbulent,
        FocMoltIntens, Combustio, FumEscala, Flames, RaigAigua
    }

    /// <summary>Control visual. Una unidad de escena corresponde a un metro.</summary>
    [DisallowMultipleComponent, AddComponentMenu("Bloc VFX/Efecto")]
    public sealed class BlocEffect : MonoBehaviour
    {
        public EffectKind kind;
        [Header("Emisión")]
        public bool playOnEnable = true;
        [Range(0, 2)] public float intensity = 1;
        [Range(.05f, 6)] public float height = 1.5f;
        [Range(.01f, 3)] public float radius = .32f;
        [Range(.1f, 2)] public float density = 1;
        [Tooltip("Usa valores distintos para desincronizar copias.")]
        public int seed = 1207;
        [Header("Aire y geometría")]
        public Vector3 wind = new Vector3(.06f, 0, 0);
        [Range(0, 3)] public float turbulence = 1;
        [Range(.1f, 4)] public float rise = 1.2f;
        [Range(1, 25)] public float smokeLifetime = 6;
        public bool collisions = true;
        public LayerMask surfaces = Physics.DefaultRaycastLayers;
        [Tooltip("Puntos en orden ascendente, en el espacio libre sobre los peldaños.")]
        public Transform[] route;
        [Header("Respuesta visual al agua")]
        public bool respondsToWater = true;
        [Range(.1f, 10)] public float coolingTime = 2.4f;
        [Range(3, 35)] public float jetSpeed = 19;
        [Range(.05f, 8)] public float spread = 1.15f;
        [Header("Luz local")]
        public bool localLight = true;
        [Range(0, 20)] public float brightness = 3.3f;

        public float Level => strength;
        public bool IsEmitting => running && water < 1 && intensity > 0;
        public bool IsFire => kind == EffectKind.Foc || kind == EffectKind.FocSuau ||
                              kind == EffectKind.FocIntens || kind == EffectKind.FocMoltIntens ||
                              kind == EffectKind.Combustio || kind == EffectKind.Flames;
        public BlocLayer[] Layers => layers;

        static readonly List<BlocEffect> fires = new List<BlocEffect>();
        BlocLayer[] layers;
        BlocLayer splash, mist;
        Transform lampAnchor;
        Light lamp;
        uint state;
        float clock, strength, water, steam, residual, flicker, impactFraction;
        bool running, burst;
        Vector3 lastNozzle;
        Quaternion lastAim;
        const float Tau = 6.28318530718f;

        void Awake()
        {
            layers = GetComponentsInChildren<BlocLayer>(true);
            foreach (BlocLayer l in layers)
            {
                l.Init();
                if (l.role == LayerRole.Splash) splash = l;
                if (l.role == LayerRole.Mist) mist = l;
            }
            lampAnchor = transform.Find("03_Llum/Focus");
            if (lampAnchor)
            {
                if (!lampAnchor.TryGetComponent(out lamp)) lamp = lampAnchor.gameObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.shadows = LightShadows.None;
                lamp.color = new Color(1f, .445f, .117f);
                lamp.enabled = false;
            }
        }

        void OnEnable()
        {
            if (IsFire && !fires.Contains(this)) fires.Add(this);
            RestartEffect();
            if (!playOnEnable) StopEffect(true);
        }

        void OnDisable()
        {
            fires.Remove(this);
            StopEffect(true);
        }

        [ContextMenu("Reiniciar en Play")]
        public void RestartEffect()
        {
            if (layers == null) return;
            foreach (var l in layers) if (l) l.ResetLayer();
            state = unchecked((uint)seed * 2654435761u) | 1u;
            lastContactFrame = -1;
            clock = steam = residual = water = impactFraction = 0;
            strength = Mathf.Clamp(intensity, 0, 2);
            flicker = 1;
            running = true;
            burst = kind == EffectKind.ExplosioGas;
            lastNozzle = transform.position;
            lastAim = transform.rotation;
            if (lamp) lamp.enabled = false;
        }

        public void StopEffect(bool clear = false)
        {
            running = burst = false;
            if (!clear) return;
            if (layers != null) foreach (var l in layers) if (l) l.ResetLayer();
            strength = residual = steam = water = 0;
            if (lamp) lamp.enabled = false;
        }

        public void SetIntensity(float value) => intensity = Mathf.Clamp(value, 0, 2);

        // Parámetro artístico acumulativo. El llamante decide dónde y cuánto aplicar.
        public void ApplyWater(float amount)
        {
            if (!respondsToWater || !IsFire || amount <= 0 || !running || water >= 1) return;
            water = Mathf.Clamp01(water + amount / Mathf.Max(.1f, coolingTime));
            steam = Mathf.Clamp01(steam + amount * 3);
            residual = Mathf.Max(residual, strength * .7f);
        }

        float Random01()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0x00ffffff) / 16777216f;
        }
        float R(float min, float max) => min + (max - min) * Random01();
        Vector3 Disk(float scale)
        {
            float a = Random01() * Tau, r = Mathf.Sqrt(Random01()) * scale;
            return new Vector3(Mathf.Cos(a)*r, 0, Mathf.Sin(a)*r);
        }

        void Update()
        {
            float dt = Mathf.Min(.1f, Time.deltaTime);
            if (dt <= 0) return;
            float t0 = clock;
            clock += dt;
            float target = running ? Mathf.Clamp(intensity, 0, 2) * (1 - water) : 0;
            strength = Mathf.MoveTowards(strength, target, dt*3.1f);
            float variation = Mathf.PerlinNoise(clock*5.2f, (seed & 511)*.19f);
            flicker = .78f + .44f * variation + .061f * Mathf.Sin(clock*29.2f);
            if (lamp)
            {
                float power = kind == EffectKind.ExplosioGas
                    ? (running ? strength * Mathf.Exp(-clock * 6.6f) * 4.5f : 0)
                    : strength * flicker;
                lamp.enabled = localLight && power > .008f;
                if (lamp.enabled)
                {
                    lamp.intensity = brightness * power;
                    lamp.range = (1.7f + 2.3f*height) * Mathf.Sqrt(Mathf.Max(.08f,power));
                    lampAnchor.localPosition = Vector3.up * (kind == EffectKind.ExplosioGas ? .2f : .32f*height*flicker);
                }
            }

            // Primero las trayectorias. Los impactos pueden añadir gotas a otras capas.
            foreach (var l in layers)
            {
                if (!l || !l.isActiveAndEnabled) continue;
                if (l.role == LayerRole.Splash || l.role == LayerRole.Mist) continue;
                Emit(l, dt);
                Advance(l, dt);
            }
            if (splash && splash.isActiveAndEnabled) Advance(splash, dt);
            if (mist && mist.isActiveAndEnabled) Advance(mist, dt);
            if (kind == EffectKind.ExplosioGas && t0 < 1.5f && clock >= 1.5f) running = false;
            burst = false;
            steam = Mathf.Max(0, steam - dt*.82f);
            residual = Mathf.Max(0, residual - dt*.13f);
            lastNozzle = transform.position;
            lastAim = transform.rotation;
        }

        void Emit(BlocLayer l, float dt)
        {
            bool gas = kind == EffectKind.ExplosioGas;
            float gain = strength;
            if (gas)
            {
                if (!burst || strength <= 0) return;
                gain = l.role == LayerRole.Flash ? 1 : density * strength;
                l.fraction += Mathf.Max(1, Mathf.Round(l.rate * gain));
            }
            else
            {
                if (l.role == LayerRole.Steam) gain = steam;
                if (l.role == LayerRole.Plume || l.role == LayerRole.Veil)
                    gain = Mathf.Max(gain, residual);
                if (l.role == LayerRole.Glow) gain = Mathf.Min(1, gain * 2);
                if (l.role == LayerRole.Tongue || l.role == LayerRole.Hearth)
                    gain = Mathf.Sqrt(gain) * flicker;
                l.fraction += l.rate * gain * density * dt;
            }
            int requested = (int)l.fraction;
            l.fraction -= requested;
            int n = Mathf.Min(requested, l.motes.Length - l.count);
            for (int j=0; j<n; j++)
            {
                float time = (j + Random01()) / n;
                Mote p = new Mote
                {
                    pos = l.transform.position, phase = Random01()*Tau,
                    seed = state | 1u, life = 1,
                    age = gas ? 0 : -time * dt
                };
                float scale = Mathf.Sqrt(Mathf.Max(.02f, strength));
                switch (l.role)
                {
                    case LayerRole.Tongue:
                    case LayerRole.Hearth:
                        bool core = l.role == LayerRole.Hearth;
                        p.width = height * R(.81f,1.22f) * (core ? .54f : 1.15f) * scale * flicker;
                        p.life = R(.49f,.95f) * (core ? .82f : 1f);
                        p.pos += Disk(radius * (core ? .92f : .74f) * scale);
                        p.pos.y += p.width*.382f;
                        p.vel = Vector3.up * (.055f * p.width) + Disk(.056f);
                        p.angle = R(-9,9) + Mathf.Clamp(wind.x*8,-23,23);
                        p.spin = R(-8,8);
                        p.advance = R(0,.35f);
                        if (collisions && Physics.Raycast(p.pos-Vector3.up*(p.width*.36f),
                            Vector3.up, out RaycastHit top, p.width, surfaces, QueryTriggerInteraction.Ignore))
                        {
                            float prev = p.width;
                            p.width = Mathf.Max(.01f,top.distance*.99f);
                            p.pos.y += (p.width-prev)*.382f;
                        }
                        break;
                    case LayerRole.Glow:
                        p.life = R(.27f,.46f);
                        p.pos.y += height*.25f*scale;
                        p.width = height * R(1.13f,1.57f)*scale;
                        break;
                    case LayerRole.Ember:
                        p.life = R(.45f,1.85f);
                        p.width = R(.007f,.022f);
                        p.pos += Disk(radius);
                        p.pos.y += gas ? .02f : R(.04f,.32f)*height;
                        p.vel = Disk(gas ? 4.3f : .5f) + Vector3.up*R(1.1f, gas ? 4.2f : 2.45f);
                        break;
                    case LayerRole.Plume:
                    case LayerRole.Veil:
                    case LayerRole.Steam:
                        bool vapor = l.role == LayerRole.Steam;
                        p.life = (vapor ? R(1.1f,2.4f) : smokeLifetime * R(.82f,1.2f));
                        p.pos += Disk(radius*(gas ? .62f : .88f));
                        float h = IsFire && !vapor ? Mathf.Min(height*scale*.49f,1.55f) : .11f;
                        if (collisions && Physics.Raycast(p.pos, Vector3.up, out RaycastHit cap,h+.08f,surfaces,QueryTriggerInteraction.Ignore))
                            h = Mathf.Max(0, cap.distance-.08f);
                        p.pos.y += h;
                        p.vel = Disk(gas ? 1.38f : .25f) + Vector3.up*rise*R(.55f,1.05f);
                        p.width = R(.78f,1.26f) * (vapor ? .84f : 1.35f+radius*1.25f);
                        p.angle = R(-24,24);
                        p.spin = R(-18,18) * turbulence;
                        p.drift = Disk(1);
                        break;
                    case LayerRole.Flash:
                        p.life = R(1.05f,1.37f);
                        p.width = height * scale * R(1.1f,1.34f);
                        p.vel = Vector3.up*.39f + Disk(.18f);
                        p.pos += Disk(radius*.33f);
                        p.angle = R(-40,40);
                        break;
                    case LayerRole.Jet:
                    case LayerRole.Drizzle:
                        bool jet = l.role == LayerRole.Jet;
                        Quaternion aim = Quaternion.Slerp(lastAim, transform.rotation, time);
                        Vector3 ring = Disk(Mathf.Tan(spread * (jet ? 1 : 3.3f) * Mathf.Deg2Rad));
                        Vector3 nozzle = Disk(radius);
                        p.pos = Vector3.Lerp(lastNozzle, transform.position, time)
                            + aim * (new Vector3(nozzle.x,nozzle.z,.01f) + transform.InverseTransformPoint(l.transform.position));
                        p.vel = aim * new Vector3(ring.x,ring.z,1).normalized * jetSpeed
                            * (jet ? R(.96f,1.03f) : R(.67f,.94f));
                        p.width = jet ? R(.032f,.049f) : R(.005f,.023f);
                        p.life = jet ? 1.6f : R(.3f,1.15f);
                        break;
                }
                l.motes[l.count++] = p;
            }
        }

        static float Envelope(float t, float fadeIn, float fadeOut)
        {
            float a = Mathf.Clamp01(Mathf.Min(t / fadeIn, (1-t) / fadeOut));
            return a*a*(3-2*a);
        }

        void Advance(BlocLayer l, float dt)
        {
            for (int i=0; i<l.count; i++)
            {
                ref Mote p = ref l.motes[i];
                float step = dt + Mathf.Min(0,p.age);
                p.age = Mathf.Max(0, p.age+dt);
                if (p.age >= p.life || !MoveAndDraw(l, i, step))
                {
                    p = l.motes[--l.count];
                    --i;
                }
            }
            l.Upload();
        }

        bool MoveAndDraw(BlocLayer l, int index, float dt)
        {
            ref Mote p = ref l.motes[index];
            float t = p.age / p.life;
            float w = p.width;
            p.angle += dt * p.spin;
            switch (l.role)
            {
                case LayerRole.Tongue:
                case LayerRole.Hearth:
                    float sway = Mathf.Sin(clock*8+p.phase) * (.038f*turbulence);
                    p.pos += (p.vel + new Vector3(sway,0,0) + wind*.20f) * dt;
                    float a = Envelope(t,.19f,.43f) * Mathf.Min(1, strength*3);
                    float y = w*(.97f+.044f*Mathf.Sin(21*clock+p.phase));
                    l.Draw(index, w*(l.role==LayerRole.Hearth ? .88f : .63f), y,
                        a, p.advance+t*(1-p.advance));
                    break;
                case LayerRole.Glow:
                    l.Draw(index, w,w, Envelope(t,.22f,.55f)*flicker*strength, t);
                    break;
                case LayerRole.Ember:
                    p.vel += (wind*.85f + Vector3.down*(kind==EffectKind.ExplosioGas ? 5 : 1.4f)
                              + Disk(.64f) - p.vel*.56f) * dt;
                    if (Sweep(ref p,dt,out _)) return false;
                    l.Draw(index,w,w,Envelope(t,.08f,.52f)*(.72f+.28f*Mathf.Sin(clock*38+p.phase)),t);
                    break;
                case LayerRole.Plume:
                case LayerRole.Veil:
                case LayerRole.Steam:
                    float underCeiling = Smoke(ref p,dt,t,l.role == LayerRole.Steam);
                    w *= .43f + 1.23f*Mathf.Sqrt(t);
                    p.angle = Mathf.LerpAngle(p.angle,0,underCeiling*dt*4.5f);
                    float width = w*(1+underCeiling*.32f);
                    float h = w*(1-underCeiling*.56f);
                    l.Draw(index,width,h,Envelope(t, .097f, .52f),t);
                    break;
                case LayerRole.Flash:
                    p.pos += dt*p.vel;
                    w *= .65f+.57f*(1-Mathf.Exp(-9*t));
                    l.Draw(index,w,w,Mathf.Clamp01((1-t)*1.6f),t);
                    break;
                case LayerRole.Jet:
                case LayerRole.Drizzle:
                case LayerRole.Splash:
                    bool core = l.role == LayerRole.Jet;
                    bool spray = l.role == LayerRole.Splash;
                    Vector3 from = p.pos;
                    float drag = core ? .052f : (spray ? 1.9f : .78f);
                    Vector3 accel = Physics.gravity + (wind-p.vel)*drag;
                    p.vel += accel*(dt*.5f);
                    bool hit = Sweep(ref p,dt,out RaycastHit contact);
                    if (core && (p.seed & 14u) == 0) Wet(from,p.pos);
                    if (hit)
                    {
                        if (core) Impact(contact, p.vel);
                        return false;
                    }
                    p.vel += accel*(dt*.5f);
                    w *= 1 + (core ? 1.08f : .34f)*t;
                    l.Draw(index,w,w,(1-t*t)*(core ? 1-.64f*t : 1),t);
                    break;
                case LayerRole.Mist:
                    p.vel = Vector3.Lerp(p.vel,wind+Vector3.up*.12f,dt*4);
                    p.pos += dt*p.vel;
                    w *= .38f+1.6f*t;
                    l.Draw(index,w,w,Envelope(t,.1f,.81f),t);
                    break;
            }
            return true;
        }

        bool Sweep(ref Mote p,float dt,out RaycastHit hit)
        {
            Vector3 delta = p.vel*dt;
            hit = default;
            if (collisions && delta.sqrMagnitude > 1e-10f &&
                Physics.Raycast(p.pos, delta, out hit, delta.magnitude, surfaces, QueryTriggerInteraction.Ignore))
            {
                p.pos = hit.point;
                return true;
            }
            p.pos += delta;
            return false;
        }

        float Smoke(ref Mote p, float dt, float t, bool vapor)
        {
            Vector3 pos = p.pos;
            float up = rise * (vapor ? 1.38f : 1) * (1-.61f*t);
            Vector3 desired = Vector3.up*up + wind + p.drift*(.09f+.22f*t);
            float e = clock*.48f;
            float j = p.phase*.14f;
            // Campo continuo de remolinos compartido por partículas cercanas.
            Vector3 flow = new Vector3(
                Mathf.PerlinNoise(pos.y*.98f-e, pos.z*.78f+j)-.5f,
                Mathf.PerlinNoise(pos.x*.81f+j, pos.z*.85f+e)-.5f,
                Mathf.PerlinNoise(pos.x*.91f+e, pos.y*.85f-j)-.5f);
            if (kind == EffectKind.FumEscala && route != null)
            {
                while (p.node < route.Length && (!route[p.node] ||
                       (route[p.node].position-pos).sqrMagnitude < .32f)) p.node++;
                if (p.node < route.Length)
                    desired = (route[p.node].position - pos).normalized * rise + wind*.45f;
            }
            desired += flow * (1.39f*turbulence);
            p.ceiling = Mathf.Max(0,p.ceiling-dt*.71f);
            if (p.ceiling>0)
                desired += p.ceiling * (p.drift*1.02f - Vector3.up*Mathf.Max(0,desired.y)*.87f);
            p.vel = Vector3.Lerp(p.vel, desired, 1-Mathf.Exp(-3.1f*dt));
            Vector3 delta = p.vel*dt;
            if (collisions && delta.sqrMagnitude > 1e-10f &&
                Physics.SphereCast(pos,.055f,delta,out RaycastHit wall,delta.magnitude+.024f,
                                   surfaces,QueryTriggerInteraction.Ignore))
            {
                Vector3 n = wall.normal;
                p.pos = wall.point+n*.085f;
                if (n.y < -.53f)
                {
                    if (p.ceiling < .2f) p.vel += p.drift*.5f;
                    p.ceiling=1;
                }
                p.vel = Vector3.ProjectOnPlane(p.vel,n);
            }
            else p.pos += delta;
            return p.ceiling;
        }

        int lastContactFrame = -1;
        void Wet(Vector3 start, Vector3 end)
        {
            Vector3 d = end-start;
            float sq = Mathf.Max(d.sqrMagnitude, 1e-8f);
            foreach (BlocEffect f in fires)
            {
                if (!f || !f.respondsToWater || f.lastContactFrame == Time.frameCount ||
                    f.water >= 1 || !f.running || f.gameObject.scene != gameObject.scene) continue;
                Vector3 origin = f.transform.position;
                Vector3 center = origin + Vector3.up * (f.height*.30f);
                Vector3 touch = start + d*Mathf.Clamp01(Vector3.Dot(center-start,d)/sq);
                Vector3 axis = origin + Vector3.up*Mathf.Clamp(touch.y-origin.y,.04f,f.height*.68f);
                float r = f.radius+.13f;
                if ((touch-axis).sqrMagnitude > r*r) continue;
                if (collisions && Physics.Linecast(axis,touch,surfaces,QueryTriggerInteraction.Ignore)) continue;
                f.lastContactFrame = Time.frameCount;
                f.ApplyWater(Mathf.Min(.1f, Time.deltaTime)*strength);
            }
        }

        void Impact(RaycastHit hit, Vector3 velocity)
        {
            impactFraction += 1;
            if (impactFraction < 5) return;
            impactFraction -= 5;
            SpawnImpact(splash,hit,velocity,false);
            if (Random01()<.22f) SpawnImpact(mist,hit,velocity,true);
        }
        void SpawnImpact(BlocLayer l, RaycastHit hit, Vector3 velocity, bool fog)
        {
            if (!l || !l.isActiveAndEnabled || l.count == l.motes.Length) return;
            Vector3 n = hit.normal;
            Vector3 side = Quaternion.FromToRotation(Vector3.up,n)*Disk(fog ? 1.5f : 3.2f);
            Vector3 v = n*R(.25f,fog ? 1.4f : 2.85f) + side + Vector3.ProjectOnPlane(velocity,n)*.078f;
            l.motes[l.count++] = new Mote
            {
                pos = hit.point + n*.025f,
                vel = v,
                life = fog ? R(.38f,.94f) : R(.17f,.67f),
                width = fog ? R(.12f,.46f) : R(.006f,.029f),
                seed = state | 1u
            };
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(.22f,.78f,.98f,.95f);
            if (kind == EffectKind.RaigAigua)
            {
                Vector3 last = transform.position;
                for (int i=1;i<=16;i++)
                {
                    float t = i*.055f;
                    Vector3 p = transform.position+transform.forward*jetSpeed*t+Physics.gravity*(.5f*t*t);
                    Gizmos.DrawLine(last,p);
                    last = p;
                }
            }
            else if (kind == EffectKind.FumEscala && route != null)
            {
                Vector3 p = transform.position;
                foreach (var target in route) if (target)
                {
                    Gizmos.DrawLine(p,target.position);
                    Gizmos.DrawWireSphere(target.position,.13f);
                    p = target.position;
                }
            }
            else
            {
                Gizmos.DrawWireSphere(transform.position,radius);
                Gizmos.DrawLine(transform.position,transform.position+Vector3.up*height);
            }
        }
    }
}
