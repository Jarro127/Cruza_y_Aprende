# Cruza y Aprende: créditos, fuentes y límites

Videojuego con fines educativos. **No es asesoría legal.**

## Arte

Todos los kits son de **Kenney** (https://www.kenney.nl), con licencia **Creative Commons Zero (CC0)**: http://creativecommons.org/publicdomain/zero/1.0/. La atribución no es obligatoria; se incluye por cortesía. Cada kit conserva su `License.txt` en `Assets/Art/Reemplazo`.

| Kit | Versión | Uso en el juego |
|---|---|---|
| Car Kit | 3.1 | Vehículos, ambulancia, patrulla y auto del modo Conductor |
| City Kit Roads | 2.2 | Calle, semáforo y señales |
| City Kit Suburban | 2.0 | Paisaje de los carriles seguros |
| Mini Characters | 2.0 | Peatón |

El tren, la barrera de bloques, las franjas de la cebra, el puente peatonal, las torretas de los vehículos de emergencia, la flecha de su entrada, el polvo del salto y el relieve del suelo (banquetas, bordillos, pasto y piedras) se armaron en el proyecto con figuras básicas. La iluminación y el post-procesado son los de Universal Render Pipeline.

Los íconos de las fichas de norma (`Assets/Art/UI/RuleIcons`) son imágenes generadas en el proyecto a partir de modelos de City Kit Roads y Car Kit. Los de la cebra y el puente peatonal usan señales genéricas del kit; no representan señales oficiales.

## Tipografía

**Liberation Sans**, con licencia **SIL Open Font License 1.1**. La licencia está en `Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt`.

**Lilita One** (título de la portada), Copyright (c) 2011 Juan Montoreano (juan@remolacha.biz), con nombre reservado «Lilita», licencia **SIL Open Font License 1.1**. Fuente: https://github.com/google/fonts/tree/main/ofl/lilitaone (descargada el 2026-11-26, sin modificar el archivo; Unity genera un atlas de letras a partir de él). La licencia está en `Assets/Art/Fonts/LilitaOne/OFL.txt` y se copia junto al ejecutable como `LilitaOne-OFL.txt`.

## Audio

**Música:** «Morning» y «Evening», Kevin MacLeod (incompetech.com). Licensed under Creative Commons: By Attribution 4.0 (http://creativecommons.org/licenses/by/4.0/). Unity las comprime a Vorbis al importarlas; en el juego se intercalan con fundidos y cambios de volumen. El desarrollador confirmó el autor y la licencia de las dos pistas en incompetech.com el 2026-11-26.

**Efectos:** paquetes **Interface Sounds** e **Impact Sounds** de **Kenney** (https://www.kenney.nl), licencia **CC0**. Cada paquete conserva su `License.txt` en `Assets/Audio`.

**Sonidos sintetizados en el proyecto** (menú de Editor de la tarea 20): bips del semáforo peatonal, campana, silbato y traqueteo del tren, claxon y sirena de dos tonos (tarea 22). No representan señales acústicas oficiales.

## Software

Hecho con Unity 6000.5.8f1 y sus paquetes Universal Render Pipeline, Input System, Localization y uGUI (con TextMesh Pro), sujetos a las condiciones de Unity.

## Fuentes de las reglas de tránsito

**Fuentes aprobadas: ninguna todavía.** Los textos del juego (mensajes de infracción, fichas de norma, folleto, consejos y práctica guiada) son borradores generales de seguridad vial sin cita oficial.

| ID | Regla en el juego | Fuente oficial vigente | Estado |
|---|---|---|---|
| R01 | Respetar el semáforo | Pendiente | No validada |
| R02 | Cruzar por la cebra | Pendiente | No validada |
| R04 | Alto total (modo Conductor) | Pendiente | No validada |
| R06 | No cruzar las vías con la barrera abajo | Pendiente | No validada |
| R07 | Usar el puente peatonal en avenidas | Pendiente | No validada |
| R08 | Ceder el paso a vehículos de emergencia | Pendiente | No validada |

Hay que verificarlas contra la legislación estatal de Nuevo León y el reglamento de tránsito del municipio que se tome como referencia.

## Límites conocidos

- Contenido pendiente de revisión: no se debe usar como referencia legal.
- La práctica guiada es un recorrido corto con una secuencia fija, en el que no se pierden vidas y se puede repetir cada paso. No representa condiciones reales de tránsito ni sirve como evaluación del aprendizaje.
- El modo Conductor es reducido: el auto avanza por casillas, sin volante ni velocidad continua, y solo entra a la calle por el paso marcado. Aplica R01, R04 y R06.
- En el modo Conductor, el alto total se simula manteniendo Espacio un tiempo fijo; en las calles con ALTO el tráfico que cruza no se detiene y las avenidas usan semáforo. Son simplificaciones de diseño.
- Entrar a las vías durante el aviso, con la barrera todavía arriba, no cuenta como infracción en el juego. Falta verificar qué exige el reglamento.
- En el juego, las avenidas anchas no tienen cebra ni semáforo y solo se cruzan por el puente peatonal. Es una simplificación de diseño; falta verificar qué exige el reglamento.
- Las emergencias son una simplificación: solo en modo Peatón y en algunas calles con cebra; la sirena sigue un horario fijo y los autos del mismo carril abren paso avanzando. El juego marca R08 si se entra a la calle desde que suena la sirena hasta que pasa el vehículo.
- La dificultad sube por zonas; es una decisión de diseño y no representa condiciones reales de tránsito.
- La gravedad de cada infracción no está definida.
- Los tiempos, velocidades y número de vidas son decisiones de diseño, no obligaciones legales.
- El criterio de estabilidad es reducido: 5 minutos de recorrido y 10 reinicios. En la versión final, los registros no permiten confirmar la duración del recorrido en el ejecutable.
- El rendimiento de la versión final no se midió.
- Solo está previsto para Windows.
