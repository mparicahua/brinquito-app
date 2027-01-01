# Pruebas a mano del hito 3 (portapapeles)

Lo que solo se puede probar con los equipos de verdad. Paso a paso en [probar-hito3.md](probar-hito3.md).
Resultado: ✅ pasa, ❌ falla (con nota), ➖ no aplica.

## P7. Prueba rápida del portapapeles de `Shell` (T11.1)

| # | Prueba | POCO |
|---|--------|------|
| P7.1 | El texto escrito por el agente se pega bien en una nota (tildes, ñ, emoji, dos líneas) | |
| P7.2 | Lo que copias en el celular aparece en PowerShell | |
| P7.3 | Tiempo de escribir y de leer (`OK en ... ms`) | |
| P7.4 | ¿Qué avisos salieron en el celular? | |
| P7.5 | ¿HyperOS pidió algún permiso? | |

## P8. Portapapeles con Brinquito (T14.2)

| # | Prueba | Requisito | POCO |
|---|--------|-----------|------|
| P8.1 | Copiar en la PC y pegar en el celular al saltar | RF-14.1 | ✅ 2027-01-01 |
| P8.2 | Texto de varias líneas con tildes y emoji llega igual | RF-15.1, RF-15.4 | |
| P8.3 | Copiar en el celular y pegar en la PC al volver con `Ctrl` derecho | RF-14.2 | ✅ 2027-01-01 |
| P8.4 | Volver sin copiar nada en el celular no cambia el portapapeles de la PC ni muestra avisos | RF-14.3 | |
| P8.5 | Un texto de más de 256 KB no pasa y el menú lo dice | RF-15.3 | |
| P8.6 | Una contraseña de un administrador de contraseñas no pasa | RF-16.1 | |
| P8.7 | Con **Compartir portapapeles** desmarcado no pasa nada | RF-16.4 | ✅ 2027-01-01 |
| P8.8 | Desconectar el cable con un texto grande devuelve el mouse a la PC | RF-7.1, RF-17.1 | |

Nota del 2027-01-01 (POCO, Android 15): Mharco copió texto en los dos sentidos y salió bien. Copiar archivos en el
administrador de archivos no pasa nada, como se espera: los archivos son el hito 4.

Nota del 2027-01-01, texto grande (menos de 256 KB): se copia bien de la PC al celular. Al saltar con ese texto, el
mouse se traba un momento, y Android muestra su vista previa de "copiado" (la que sale siempre que algo entra al
portapapeles en Android 13 o más nuevo). La traba es porque el agente pone el texto en el mismo hilo que mueve el
puntero. Arreglado en el PR 10: el texto se escribe en otro hilo y solo las teclas esperan a que termine (máximo
500 ms). Falta volver a probarlo en el POCO.
