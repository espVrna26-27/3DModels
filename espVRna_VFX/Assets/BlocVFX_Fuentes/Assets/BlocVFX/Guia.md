# Bloc VFX para Unity 6000.4.0f1 y URP

Once prefabs independientes para la representación visual de un incendio en un bloque de viviendas. El paquete contiene 53 capas, tres atlas de 2048 × 2048 con 64 fotogramas cada uno, un shader de partículas, materiales, scripts y una escena de prueba. Los nombres de los efectos y sus hijos están en catalán. Esta guía y los controles de la muestra están en castellano.

> **Alcance para el equipo de formación.** El sistema representa efectos visuales con parámetros artísticos. Carece de validación experimental para incendios reales. No predice propagación, temperaturas, presión, gases tóxicos, visibilidad, estratificación, consumo de oxígeno ni tiempos de extinción. No debe emplearse para tomar decisiones de intervención, puntuar maniobras o sustituir directamente un simulador validado.

## Puesta en marcha

1. Abre un proyecto 3D con **Universal Render Pipeline** activo. En **Project Settings → Quality** revisa el nivel usado y en **Graphics** comprueba el asset URP. Se recomienda espacio de color **Linear**.
2. En **Assets → Import Package → Custom Package…** elige `BlocVFX_URP.unitypackage` e importa todos sus elementos. Como alternativa, descomprime el ZIP y copia únicamente la carpeta `Assets/BlocVFX` y su archivo `BlocVFX.meta` dentro de `Assets`. Usa un solo método. El generador de texturas se queda fuera del proyecto.
3. En el asset URP activa **Depth Texture** para suavizar las intersecciones. En la cámara usa **Use Pipeline Settings** o fuerza la textura de profundidad. Para ver la luz puntual activa **Additional Lights** por píxel. HDR y una cantidad moderada de Bloom son opcionales. La importación conserva los ajustes de tu proyecto.
4. Espera a que termine la compilación. Ejecuta **Herramientas → Bloc VFX → Comprobar paquete**. La consola debe indicar 11 prefabs y 53 capas. Esta comprobación carga las jerarquías, revisa las referencias y monta los sistemas en copias temporales.
5. Abre `Assets/BlocVFX/Demo/BlocDemo.unity` y pulsa **Play**. La habitación, la escalera y la cámara se crean al comenzar. Antes de Play solo aparecerá el objeto de control. Usa **Anterior**, **Siguiente**, **Reiniciar**, el deslizador de intensidad y **Aplicar agua** en los fuegos.
6. Para integrar un efecto en otra escena arrastra un prefab de `Assets/BlocVFX/Prefabs`. Trabaja a escala de un metro por unidad y conserva la escala del padre en (1, 1, 1). Coloca la base de las llamas unos centímetros por encima de la superficie.

## Catálogo

| Prefab | Uso | Capas |
| --- | --- | ---: |
| 01_Fum | Columna y remolinos con ascenso y deriva | 2 |
| 02_Foc | Fuego base con llama, núcleo, brasas, humo, vapor y resplandor | 7 |
| 03_Explosio_de_gas | Pulso luminoso, expansión visual, chispas y humo residual | 4 |
| 04_Foc_amb_menys_forca | Fuego pequeño y menos emisión | 7 |
| 05_Foc_amb_mes_forca | Llama más ancha y mayor columna de humo | 7 |
| 06_Fum_mes_turbulent | Humo con remolinos y deriva más marcados | 2 |
| 07_Foc_amb_encara_mes_forca | La mayor altura e intensidad de los cuatro fuegos | 7 |
| 08_Combustio | Combustión lenta con brasas, llama baja intermitente y humo | 7 |
| 09_Fum_a_lescala | Humo guiado por ocho puntos de paso editables | 2 |
| 10_Flames | Llama y resplandor para combinar con un emisor de humo propio | 4 |
| 11_Raig_daigua | Núcleo del chorro, gotas periféricas, salpicaduras y pulverización | 4 |

La explosión se reproduce una vez al activar el objeto. Para verla otra vez pulsa **Reiniciar** o llama a `RestartEffect()`. Es una animación de expansión y enfriamiento, sin modelo de combustibles, presión, daños ni fuerzas sobre la escena.

## Jerarquía y edición

Ejemplo del fuego base en la ventana Hierarchy.

```text
02_Foc                            BlocEffect
├── 01_Combustio
│   ├── 01_Llengues               BlocLayer
│   ├── 02_Nucli                  BlocLayer
│   └── 03_Brases                 BlocLayer
├── 02_Aire
│   ├── 01_Fum                    BlocLayer
│   ├── 02_Filaments              BlocLayer
│   └── 03_Vapor_en_refredar      BlocLayer
└── 03_Llum
    ├── Focus                     Light durante Play
    └── Halo                      BlocLayer
```

**BlocEffect** lleva el reloj común, el aire y las colisiones. Cada **BlocLayer** crea o reutiliza un **Particle System** y su renderer al entrar en Play. El código calcula la posición y edad de cada partícula en coordenadas mundiales y actualiza el sistema con `SetParticles`. Es normal ver Emission desactivado y el reloj nativo pausado. El botón de previsualización aislado de Shuriken no ejecuta la dinámica.

Si prefieres tener los componentes nativos guardados en los prefabs, sal de Play y ejecuta **Herramientas → Bloc VFX → Crear copias con Particle System**. Se creará una carpeta nueva en Assets. Mantén los scripts, materiales y texturas originales como dependencias. Ajusta la dinámica en BlocEffect y BlocLayer, ya que el código configura los módulos al iniciar.

| Control | Qué cambia |
| --- | --- |
| Intensity | Multiplica la emisión. Cero la reduce hasta detenerla y las partículas existentes terminan su recorrido. |
| Height, Radius | Tamaño visual y área de origen. El fuego base usa 1,42 m de referencia. Los cuatro perfiles varían también en turbulencia, humo, luz y brasas. |
| Density, Seed | Cantidad de partículas y variación aleatoria. Usa semillas distintas al duplicar un mismo efecto. |
| Wind, Rise, Turbulence | Deriva en ejes mundiales, ascenso del humo y amplitud de remolinos. |
| Smoke Lifetime | Duración de las partículas de humo. Ajusta este parámetro al tamaño de la estancia. |
| Collisions, Surfaces | Consultas a colliders 3D de las capas seleccionadas. Se ignoran triggers y, por defecto, Ignore Raycast. |
| Local Light, Brightness | Activa la luz puntual y modifica su intensidad. Su posición sigue al efecto. |
| Jet Speed, Spread | Velocidad inicial y apertura artística del chorro. El eje azul local +Z marca su dirección. |
| Responds To Water, Cooling Time | Permiten la atenuación artística y ajustan la velocidad de la transición. No representan capacidad de extinción real. |
| Rate, Capacity, Size, Opacity, Tint | Controles de cada hijo. En la explosión Rate cuenta el pulso inicial. Los impactos nacen por contacto. Cambia Capacity antes de Play. |

## Adaptación a un edificio

- **Paredes, suelos y techos.** Añade colliders 3D sólidos y selecciona sus capas en Surfaces. El humo desvía su centro al encontrar obstáculos y se extiende bajo el techo. Los bordes de las partículas pueden atravesar zonas estrechas. La textura de profundidad reduce el corte visual en geometría opaca. Las puertas y ventanas se representan mediante sus colliders.
- **Escalera.** Coloca el padre al principio del primer tramo. Mueve los hijos `02_Recorregut/P01` a `P08` por el aire libre sobre los peldaños y rellanos. La línea azul del padre seleccionado muestra el orden de Route. Para más tramos añade puntos y amplía esa lista. Comprueba que cada segmento esté despejado y que Smoke Lifetime permita alcanzar el último punto. Es una ruta dirigida, sin cálculo automático del tiro de escalera.
- **Agua.** Haz hijo el prefab 11 de la salida de la manguera. Oriéntalo por +Z y excluye la capa del operador y del equipo en Surfaces. La gravedad del proyecto curva la trayectoria. Un impacto sólido genera gotas y neblina. Al atravesar el volumen de un fuego compatible de la misma escena, el agua reduce el nivel visual y aparece vapor. La extinción queda registrada hasta `RestartEffect()`. La prueba de contacto muestrea parte del chorro y limita la respuesta a una aplicación por fotograma y foco.
- **Llamas compuestas.** Usa 10 con 01 o 06 cuando necesites dirigir el humo por separado. Los perfiles 02, 04, 05, 07 y 08 ya incluyen humo.
- **Rendimiento.** Los tres atlas RGBA sin compresión ocupan cerca de 64 MiB con mipmaps. Comprueba el coste de transparencias, luces y consultas de colisión con el Profiler en el dispositivo final. Reduce Density y apaga luces lejanas si hace falta. Los sistemas activos se actualizan aunque estén fuera de cámara.

## Integración desde C#

Ejemplo para un componente con una referencia asignada a un padre del efecto.

```csharp
using BlocVFX;
using UnityEngine;

public sealed class ControlDelEjercicio : MonoBehaviour
{
    [SerializeField] BlocEffect foco;

    public void Variar(float valor) => foco.SetIntensity(valor);
    public void Detener() => foco.StopEffect();
    public void Limpiar() => foco.StopEffect(true);
    public void Reiniciar() => foco.RestartEffect();
    public float NivelVisual => foco.Level;
}
```

Si utilizas un archivo asmdef propio, añade una referencia a `BlocVFX.Runtime`. Para que un modelo externo determine el estado del fuego, desactiva Responds To Water y conduce la intensidad con datos ya calibrados. La unidad de Level es relativa. No la interpretes como potencia térmica.

## Comprobaciones antes de una demostración

1. Compara los cuatro perfiles a la misma distancia. Revisa el aspecto desde cerca y en vistas laterales. El fuego y el humo emplean planos orientados a cámara con animación interna. Esta técnica tiene límites apreciables en visión estereoscópica y al entrar en el humo.
2. Activa 03 dos veces con Reiniciar. Comprueba que cada activación produzca un único pulso y que después se disipe el humo.
3. Observa el ascenso de 09 por ambos tramos. Mueve un punto y verifica la nueva dirección. Revisa techos y tabiques desde la habitación contigua.
4. En 02, pulsa Aplicar agua. El nivel debe bajar, con vapor y humo residual. Interpón después una pared sólida entre la boquilla y el foco y reinicia. El agua debe impactar en la pared. Repite desde diferentes ángulos.
5. Si un material aparece rosa, comprueba el pipeline activo y los errores de shader en Console. Si el atlas se ve como una cuadrícula, comprueba que el material use `BlocVFX/Particules URP` y que BlocLayer configure los flujos UV, AgePercent y StableRandomX.
6. Para formación operativa, compara cada escenario con ensayos instrumentados o un modelo de incendios validado para esa geometría. Acordad con los responsables técnicos las métricas y tolerancias antes de usarlo para evaluar decisiones.

## Qué se ha probado

Se compilaron por separado los ensamblados de ejecución y editor con las bibliotecas de Unity 6000.4.0f1. Se compilaron el vértice y el fragmento del shader mediante DXC y cabeceras de URP de la rama 6000.4. Se comprobaron los enlaces entre los archivos y la jerarquía. Los tres atlas se regeneraron con el mismo contenido binario.

Se ejecutó la lógica de BlocEffect fuera de Unity a 24, 60 y 120 fotogramas por segundo mediante sustitutos de reloj, ruido, colisiones y renderizado. Se verificaron emisión, reinicio, pulso, ruta, impactos, vapor y oclusión del chorro en una geometría simplificada. Son pruebas funcionales y no miden el rendimiento real. El vídeo externo usa esos datos y los atlas con una composición propia. La secuencia de la escalera está acelerada 1,5 veces.

El editor Unity no estaba instalado. Queda por confirmar en vuestro proyecto la importación, el renderizado de URP, las colisiones sobre la geometría final y el rendimiento en el equipo de destino.
