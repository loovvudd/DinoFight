# DinoFight

Juego de lucha 2.5D para una a cuatro personas: dinosaurios en pixel art dentro de escenarios 3D de vóxeles.
Hecho con Unity 6000.3 (URP e Input System).

## Jugar

Abre `Assets/DinoFight/Scenes/MainMenu.unity` (o el menú **DinoFight > Abrir menú principal**) y pulsa Play.

| Acción | Teclado izquierdo | Teclado derecho | Mando |
| --- | --- | --- | --- |
| Moverse | A / D | ← / → | Stick o cruceta |
| Saltar (dos veces en el aire con VITA) | W o Espacio | ↑ | A o Y |
| Atacar | F | J | X |
| Especial | Mantener F | Mantener J | Mantener X |
| Bloquear | G | K | LT o RT |
| Embestir; mantener para correr | H o Shift | L | B, LB o RB |
| Bajar de una plataforma | S | ↓ | Stick abajo |
| Pausa | Esc o P | Esc o Retroceso | Start |

### Porcentaje y combos

No hay barra de salud: cada golpe suma **porcentaje**, y cuanto más alto, más lejos sales despedido. Solo se pierde una
vida al salir de los límites del escenario. Al volar, mantén una dirección para desviar un poco la trayectoria.

| Ataque | En el suelo | En el aire |
| --- | --- | --- |
| Sin dirección | Cadena de tres golpes (pulsa tres veces) | Giro |
| Lado | Patada (remate) | Patada voladora (remate) |
| Arriba | Gancho | Gancho para volver al escenario, uno por salto |
| Abajo | Coletazo que levanta al rival | Pisotón que lanza hacia abajo |
| Durante la embestida | Topetazo que levanta al rival | Topetazo |

Al acertar un golpe puedes **cancelarlo** en un salto, una embestida u otro ataque distinto. Ejemplo: coletazo, salto,
giro, salto, patada voladora. Repetir el mismo ataque le quita fuerza, y los combos largos aturden cada vez menos.

En el aire solo hay **una embestida** hasta volver a tocar el suelo.

Bloquear justo antes del golpe lo desvía y aturde al rival.

### Especiales

Mantén pulsado atacar: sale el golpe normal y, si el especial está cargado (barra dorada), enlaza con él. Funciona en
el suelo, en el aire y en mitad de cualquier combo.

| Dinosaurio | Especial | Qué hace |
| --- | --- | --- |
| DOUX, equilibrado | Chorro jurásico | Bola de agua que levanta al rival para seguir el combo. Un desvío la devuelve |
| MORT, fuerza | Cepo de hierro | Embestida lenta y brutal que ningún golpe interrumpe |
| TARD, defensa | Terremoto | Ondas de roca a ambos lados. En el aire cae en picado |
| VITA, velocidad | Carrera rayo | Atraviesa al rival con varios golpes, invulnerable. Pulsa atacar otra vez para una segunda carrera, en la dirección que quieras |
| COLE, alcance | Bumerán de hueso | Golpea a la ida y a la vuelta |
| KIRA, control | Rugido sónico | Aparta a todos los que tenga cerca, por delante y por detrás |
| KURO, sorpresa | Paso sombrío | Aparece a la espalda del rival más cercano. Golpea fuerte, pero aguanta poco |
| MONO, resistencia | Aliento glacial | Congela al rival y lo deja a merced del siguiente golpe |

### De 2 a 4 jugadores

En **Multijugador** cada persona se une pulsando aceptar en su control: una mitad del teclado o un mando propio. Arriba y
abajo añaden o quitan CPU. En **1 jugador** también puedes sumar hasta tres CPU. Gana el último en pie.

La última casilla, el **huevo sorpresa**, elige un dinosaurio al azar que nadie haya escogido ya.

### Objetos

Al elegir escenario, la fila **Objetos** abre un panel que activa o desactiva cada uno y elige cuántos caen: chuletón (cura), fruta de fuego (gigante), seta
pigmea (trampa), ámbar (invulnerable), helecho (velocidad), pluma (planear y dos saltos más), caparazón (no te mueven),
colmillo tótem (especial cuatro veces más rápido), huesos danzantes (te rodean y golpean), soplo glacial (congela), huevo
volcánico (bomba) y lluvia de meteoritos.

## Organización

```
Assets/DinoFight
  Art, Audio        gráficos y sonido
  Data              fichas editables: dinosaurios, ataques, objetos, CPU, escenarios
  Prefabs, Scenes   luchador, núcleo de combate y las cinco escenas
  Scripts/Runtime   juego (por áreas: Fighters, AI, Match, Stage, UI...)
  Scripts/Editor    generador de contenido y de vóxeles
  Tests             pruebas de reglas (EditMode) y de partida (PlayMode)
Assets/NewSprites   hojas originales de los dinosaurios
Tools               scripts de Python que dibujan las hojas y componen la música
```

- **Equilibrar**: edita las fichas de `Data`; no hace falta tocar código. Para que las eliminaciones lleguen antes o
  después, cambia `GrowthScale` en `Scripts/Runtime/Fighters/Launch.cs`.
- **Añadir un objeto**: crea su ficha en `DataBuilder.BuildItems`; aparece solo en el panel de objetos y en los combates.
- **Añadir un dinosaurio**: añade su hoja en `Tools/art/build_dinos.py`, su ficha en `DataBuilder` y regenera.
- **DinoFight > Regenerar contenido** vuelve a crear fichas, prefabs y escenas desde el código. Sobrescribe los cambios hechos a mano.

## Créditos

Dinosaurios originales de Arks (@ScissorMarks).
