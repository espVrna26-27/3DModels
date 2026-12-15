# Generación de las texturas

Esta utilidad se ejecuta fuera de Unity. El paquete ya contiene los tres atlas terminados.

En Linux, con g++ compatible con C++17 y OpenMP, Python 3, NumPy y Pillow, ejecuta `python3 generar.py` desde una carpeta que admita escritura. El proceso crea `Atlas_generados` en la carpeta actual y se detiene si ya existe. Para repetirlo, utiliza otra carpeta de salida. No hay que importar el generador en Unity.

Los valores del campo tridimensional son adimensionales. Su evolución mediante advección, flotación, vorticidad y proyección genera texturas para el shader. El resultado depende del compilador, la CPU y las opciones de coma flotante. La semilla es fija.

Cada PNG contiene ocho filas por ocho columnas, con el primer fotograma arriba a la izquierda. Los canales se leen como datos lineales. El alfa representa cobertura. En Flama, RGB contiene señales de intensidad para formar el color emisivo. En Fum y Esclat, R aproxima la luz incidente, G la emisión y B la densidad local. Los colores de los PNG vistos fuera del shader son auxiliares.

Para probar un atlas nuevo, duplica el material en Unity y asígnale la textura generada. Configura sRGB desactivado, Alpha Is Transparency desactivado, Wrap Mode Clamp, tamaño máximo 2048 y sin compresión. Sustituye el material en BlocLayer. La propiedad Capa selecciona la interpretación del atlas. Conserva el valor del material original.
