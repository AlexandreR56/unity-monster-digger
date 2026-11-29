# Packages

Version de l’éditeur et dépendances directes dans
[ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt),
[manifest.json](../Packages/manifest.json) et [packages-lock.json](../Packages/packages-lock.json).

URP 17.5.0, Input System 1.19.0, uGUI 2.5.0 et Visual Studio Editor 2.0.26
viennent du registre Unity. Autres modules directs : Android JNI, image conversion,
particules et web requests. TextMesh Pro et SDK de monétisation sont décrits dans
[l’architecture](../docs/TECHNICAL_DESIGN.md).

Layer Lab GUI-TheStone fournit les cadres, compteurs, boutons, pictogrammes
et le graphisme du joystick de `Main`. Le mouvement, la pause, les réglages
audio et le portefeuille utilisent toujours les composants Brototo. Les assets
GUI Pro-FantasyRPG restent référencés par la recette Foundation. Les deux
fournisseurs conservent leurs GUID d’origine.
