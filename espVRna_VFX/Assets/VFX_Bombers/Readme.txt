BOMBERS VFX - Pack de efectos editables
Version objetivo: Unity 6000.4.0f1, Universal Render Pipeline (URP)
----------------------------------------------------------------
INSTALACION (ZIP)
1. Guarda una copia de seguridad de tu proyecto y abre Unity 6000.4.0f1.
2. Extrae este ZIP. Copia la carpeta Assets/BombersVFX a la carpeta Assets
   de tu proyecto (no sustituyas ProjectSettings ni Packages).
3. Espera a que termine la importacion y compilacion.
4. Tools > Bombers VFX > 1 - Generate all 11 VFX.
5. Tools > Bombers VFX > 2 - Open demo scene. Pulsa Play y elige un efecto.
   Si quieres exportar el paquete con los prefabs ya serializados: opcion 3.

INSTALACION (UNITYPACKAGE, si utilizas el archivo alternativo)
Assets > Import Package > Custom Package; selecciona el archivo y luego Import.
Despues ejecuta el paso 4 anterior. No importes el ZIP y el unitypackage a la vez.

El paquete de origen incluye codigo, shader y PNG. Los .prefab, .mat y .unity
se generan en TU Editor para evitar archivos YAML incompatibles con tu version.
El generador solo escribe dentro de Assets/BombersVFX/Generated; si se vuelve a
usar pide confirmacion. Guarda personalizaciones fuera de Generated.

EFECTOS (Generated/Prefabs)
01 Fum                - dos capas de humo animado y colisiones.
02 Foc                - llama sostenida, detalle, nucleo HDR, brasas, humo y luz.
03 Explosio Gas        - evento visual de destello, fuego y humo; no fisica real.
04 Foc Menys Forca     - fuego bajo.
05 Foc Mes Forca       - fuego alto.
06 Fum Turbulent       - humo con turbulencia mayor, direccion dominante.
07 Foc Maxima Forca    - fuego muy intenso.
08 Combustio           - combustion visual incipiente, brasa, humo y llama baja.
09 Fum Escala          - emisores orientados por tramo y rellano.
10 Flames              - llamas sin humo ni brasas, con nucleo y luz.
11 Raig Aigua          - chorro, gotas y niebla; orienta el eje local +Z.
Extras: VFX_01_Fum_Interior, VFX_01_Fum_Exterior, VFX_01_Fum_Sostre.
El emisor Sostre no arranca automaticamente. Colocalo bajo el techo, ajusta la
caja Shape a la habitacion, y activalo desde el controlador cuando corresponda.
No representa por si solo una capa volumetrica ni una acumulacion fisica.

DEMO
Generated/Scenes/Bombers_VFX_Lab.unity. En Play, el panel permite cambiar el
VFX, el viento, la direccion, la emision y Play/Stop/Reset. La explosion visual
solo ocurre al pulsar TRIGGER EXPLOSION (VFX). El slider de intensidad modifica
la emision continua y la luz, no los bursts, tamanos ni la potencia termica.
Los limites maxParticles pueden limitar emisiones con intensidad cercana a 2.
La demo usa IMGUI para pruebas en PC, no es una interfaz VR de produccion.

INTEGRACION
Arrastra el prefab al escenario. Cada prefab contiene BombersEffect. Los
sistemas de particulas no tienen Play On Awake porque el controlador arranca
en Play Mode; en Scene View puedes seleccionar y simularlos manualmente.
Unidades asumidas: 1 unidad de Unity = 1 metro. No escales el root sin revisar
el modulo Main, las velocidades, la luz y las colisiones.

Crea un objeto Bombers_Wind con componente BombersWind, o usa el de la demo.
Asigna su referencia al campo Wind del componente BombersEffect para control
explicito. Los efectos sin referencia usan el primer BombersWind activo.
El viento se controla en ejes mundiales; cada capa tiene su propia sensibilidad
y un filtro temporal para evitar cambios nerviosos. No se conecta a Wind Zone
por defecto: integra tu sistema existente mediante BombersWind.SetVelocity().
Ejemplo C# (dentro de tu componente):
    using BombersVFX;
    wind.SetVelocity(new Vector3(0.7f, 0f, 0.3f));
    effect.BindWind(wind);
    effect.SetIntensity(1f);
    effect.PlayEffect();
    effect.StopEffect(); // deja que mueran las particulas existentes
    effect.StopEffect(true); // limpia inmediatamente
Para el agua, instancia el prefab en la boquilla y orienta su +Z hacia el
objetivo. El efecto arranca de serie; desmarca Auto Start antes de jugar para
activarlo con PlayEffect y StopEffect. Usa colliders en las superficies.
No calcula caudal, enfriamiento, extincion ni transporte de gas.

RENDER
Shader propio URP unlit, alpha/aditivo, color, brillo HDR y mezclado de frames.
Los atlas de 16 frames usan movimiento periodico y padding. No incluyen una
secuencia de encendido y apagado en cada llama. Los frames de fuego conservan
la textura del atlas previo; la animacion se reconstruyo con deformaciones
periodicas, no es una captura de fuego real o simulacion CFD.
Para halo: habilita HDR y Post Processing en la camara, Global Volume > Bloom
(Threshold 1, Intensity 0.25-0.45 como punto de partida). La demo no instala ni
modifica el perfil Volume del proyecto. Si usas profundidad de camara (Depth
Texture), puedes aumentar Soft intersection distance en los materiales de
humo (0.15-0.35) y fuego (0.03-0.08). Por defecto esta en 0 para que el efecto
funcione sin depender de un depth texture activo.

VALIDACION Y LIMITACIONES
El codigo se preparo para la API de Unity 6.4 y se comprobaron estructura,
archivos, texturas, referencias y empaquetado fuera del motor. No se dispone
 del Editor Unity en el entorno de generacion: no hay compilacion, importacion,
render ni medicion de FPS verificados. Comprueba Console al importar, Play en
la demo, apariencia desde varios angulos, stereo XR y Profiler en el hardware
objetivo. Usa las capas de colision apropiadas para evitar coste innecesario.
La demo se genera en una escena separada, no modifica tu escena existente.
Los efectos son exclusivamente visuales; no estan validados para tomar
 decisiones de seguridad, entrenar sobre dinamica real de incendios o estimar
visibilidad, calor, presion, toxicidad, extincion o propagacion. En el simulador
real esos estados deben venir del modelo de escenario y validarse por expertos.

Referencias API:
https://docs.unity3d.com/6000.4/Documentation/ScriptReference/ParticleSystem.TextureSheetAnimationModule.html
https://docs.unity3d.com/6000.4/Documentation/ScriptReference/ParticleSystem.CollisionModule.html
https://docs.unity3d.com/6000.4/Documentation/Manual/PartSysVertexStreams.html
