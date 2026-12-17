# Cambio de Formato Fase 2 TPM · MultiPack Fardellatrice F 700

Simulador 3D en primera persona (Unity) del cambio de formato de la enfardadora MultiPack F 700:
guías, rodillitos, contador de estuches por fila, cepillo, placa roja, rodillo antes de la enfardadora,
placas de los empujadores 1 y 2 (un tornillo Allen cada una), placa dorada con giro excéntrico, film,
sellado, placa de espera y túnel. Productos: Acetaminofén, Ulgarin y Letisan.

## Jugar en línea
**https://jarodriguezf2002-collab.github.io/simulador-f700-cambio-formato/**

La versión en línea está en `web/index.html`: es el mismo simulador hecho para el navegador (three.js),
sin necesidad de Unity. Funciona en Chrome, Edge o Firefox de computador (haga clic en el juego para
controlar la vista) y también en celular o tableta con controles táctiles.

## Cómo se publica
El flujo `.github/workflows/publicar-web.yml` publica la carpeta `web/` en GitHub Pages cada vez que hay
cambios en `main` (en *Settings → Pages* la fuente debe ser **GitHub Actions**).
Para cambiar el juego en línea basta con editar `web/index.html`.

El proyecto Unity (carpeta `Assets/`) sigue disponible para abrirlo en el editor.

## Jugar en el editor
Abra el proyecto en Unity, espere a que se cree la escena `Assets/Scenes/F700_Simulacion.unity` y pulse **Play**.
El simulador está en un solo archivo: `Assets/F700Simulador.cs`.
