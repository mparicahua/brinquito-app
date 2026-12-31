# Pruebas a mano del hito 2 (teclado)

Lo que solo se puede probar con los equipos de verdad. Paso a paso en [probar-hito2.md](probar-hito2.md).
Resultado: ✅ pasa, ❌ falla (con nota), ➖ no aplica.

## P5. Prueba rápida del teclado UHID (T7.1)

| # | Prueba | POCO |
|---|--------|------|
| P5.1 | Aparece "Brinquito Teclado" en Teclado físico | |
| P5.2 | Se puede elegir *Español (Latinoamérica)* | |
| P5.3 | Sale `Hola ñ @ á` | |
| P5.4 | La segunda vez recuerda la distribución | |
| P5.5 | ¿Salió un aviso al conectarse? | |

## P6. Teclado con Brinquito (T10.2, T10.3)

| # | Prueba | Requisito | POCO |
|---|--------|-----------|------|
| P6.1 | El texto con `ñ`, tildes, `¿?`, `@` y `< >` sale igual | RF-9.1, RF-10 | |
| P6.2 | Mantener una tecla la repite | RF-9.3 | |
| P6.3 | En Windows no se escribe nada mientras el mouse está en el celular | RF-9.2 | |
| P6.4 | `Ctrl` izquierdo + `C` / `V`, `Shift` + flechas, `Enter`, `Supr`, `Inicio`, `Fin` | RF-11.1 | |
| P6.5 | `Win`, `Alt+Tab` y `Esc` llegan al celular (anotar qué hace cada una) | RF-11.2 | |
| P6.6 | Las teclas de volumen cambian el volumen de la PC | RF-11.4 | |
| P6.7 | `Ctrl` derecho vuelve sin teclas pegadas en el celular ni en la PC | RF-12 | |
| P6.8 | Con el mouse en la PC, el teclado de la pantalla del celular sale normal | RF-13 | |
| P6.9 | Desconectar el cable al escribir devuelve todo a la PC | RF-7.1 | |
| P6.10 | Ida y vuelta del latido (mediana / p95) e intervalos | RF-9.5 | |
