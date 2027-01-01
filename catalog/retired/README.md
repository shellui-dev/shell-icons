# Retired icons

Icons that Lucide removed after they shipped in a stable ShellIcons version. They keep working on every target, with a compiler warning, until our next major version. Then we delete them from here.

`scripts/sync-lucide.ps1` fills this folder: an icon the new Lucide version no longer has moves here, unless Lucide only renamed it. The one exception is a logo Lucide removed for trademark reasons; delete those with `-Drop <name>`.

Don't add icons by hand. Your own icons belong in [`../custom`](../custom/README.md).
