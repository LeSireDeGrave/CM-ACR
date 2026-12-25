# Contrôle des dépendances — V1.0.0

Date du contrôle : 25 décembre 2026.

## Résultat NuGet

Deux tentatives de `dotnet list package --vulnerable --include-transitive` ont échoué avant de retourner les résultats : `api.nuget.org` est inaccessible depuis cet environnement (proxy local `127.0.0.1:9`, connexion refusée). Ce n'est pas un audit NuGet réussi.

## Source officielle alternative

Vérification manuelle de la base officielle [GitHub Advisory Database](https://github.com/github/advisory-database), sur les versions directes et transitives résolues par le projet :

- SharpCompress 0.50.12 : l'avis examiné GHSA-6c8g-7p36-r338 affecte les versions antérieures à 0.48.0; 0.50.12 est au-dessus de la version corrigée.
- SkiaSharp 3.119.4 : GHSA-j7hp-h8jx-5ppr est corrigé en 2.88.6; 3.119.4 est au-dessus.
- Tmds.DBus.Protocol 0.94.1 : GHSA-xrw6-gwf8-vvr9 est corrigé en 0.92.0; 0.94.1 est au-dessus.
- Aucun avis GitHub-reviewed correspondant n'a été trouvé dans les références recherchées pour les autres paquets Avalonia, HarfBuzzSharp et MicroCom.Runtime résolus.

Paquets directs : Avalonia, Avalonia.Desktop, Avalonia.Fonts.Inter et Avalonia.Themes.Fluent 12.2.2; SharpCompress 0.50.12. Paquets transitifs et versions résolues : Avalonia.Angle.Windows.Natives 2.1.27548.20260419; Avalonia.BuildServices 12.0.0; Avalonia.FreeDesktop, Avalonia.FreeDesktop.AtSpi, Avalonia.HarfBuzz, Avalonia.Native, Avalonia.Remote.Protocol, Avalonia.Skia, Avalonia.Win32 et Avalonia.X11 12.2.2; HarfBuzzSharp et ses paquets d'assets natifs 8.3.1.3; MicroCom.Runtime 0.11.7; SkiaSharp et ses paquets d'assets natifs 3.119.4; Tmds.DBus.Protocol 0.94.1.

La consultation manuelle couvre les avis publiés et révisés par GitHub. Elle ne remplace pas l'audit automatisé NuGet et ne peut pas déclarer l'absence d'avis non révisés.

Références : [SharpCompress GHSA-6c8g-7p36-r338](https://github.com/advisories/GHSA-6c8g-7p36-r338), [SkiaSharp GHSA-j7hp-h8jx-5ppr](https://github.com/advisories/GHSA-j7hp-h8jx-5ppr), [Tmds.DBus.Protocol GHSA-xrw6-gwf8-vvr9](https://github.com/advisories/GHSA-xrw6-gwf8-vvr9).
