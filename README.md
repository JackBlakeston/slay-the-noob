# Slay the Noob

<p align="center">
  <img src="assets/workshop-cover.png" width="420" alt="The Silent and Defect stand beside a tearful Ironclad wearing the NOOB hat.">
</p>

**Whoever deals the least damage in a co-op run wears the NOOB hat.** Overtake a teammate and the hat moves to their head. Tie for last and everyone gets a break.

At rest sites, the Cage of Shame drops over the hat wearer with a clang. It uses the same run totals as combat and lets clicks pass through. The clang follows the master and sound effects volume settings.

By **Jack Blakeston** · [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865189688) · [Required damage meter](https://steamcommunity.com/sharedfiles/filedetails/?id=3809103316)

A client-side cosmetic for Slay the Spire 2. Install the same build and StS2 Damage Meter & Logs 0.9.7 on each machine that should draw the hat. Enable CombatStats. Dynamic Santa Hat can be disabled. Turn it off when checking the fit so both hats do not overlap.

## Save profiles

Damage Meter 0.9.7 uses the normal save folder when running alone. With just these two cosmetic mods enabled, Slay the Noob preserves that choice. With any additional mod, the game and your other mods determine the save folder. Progress earned in a separate modded profile stays there. This fix never copies, merges or deletes saves.

## Install

Subscribe to both Workshop items above. For a manual build, run the staging script below and copy the two files from `bin/workshop/content` into `mods/SlayTheNoob/` while the game is closed. Use only one installation at a time. Replace the old preview if present. Enable Slay the Noob in the game and restart if prompted. On macOS the default location is

    ~/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/

For Windows and Linux use the mods directory beside the game executable. To uninstall, remove only the SlayTheNoob subfolder while the game is closed.

## Check the fit and score

In co-op start with a tie, deal damage with one player, then have the other overtake them. Check the second fight against the meter's whole-run totals. The meter includes the active fight. This build uses its raw DamageDealt score (hitter attribution), even if the overlay is configured to give Vulnerable credit to the applier. No support adjustment or network traffic is added. A tie at the minimum hides the hat, as do missing scores and a fallen wearer. Players are identified by NetId.

The game API and head measurements may change with patches or replacement skins. If the fit is off, capture a screenshot with the character name, game build and any skin mods. For a load problem check the game log for SlayTheNoob and CombatStats.

## Build and tests

Use .NET 9 and the installed Workshop assembly. These commands assume the default Mac Steam library. The beta reference package contains only compile-time metadata. Do not copy dependency DLLs into this mod.

    export MeterPath="$HOME/Library/Application Support/Steam/steamapps/workshop/content/2868840/3809103316/CombatStats.dll"
    dotnet build -c Release SlayTheNoob.csproj
    dotnet run -c Release --project tests/Rules.csproj

For the optional test scene use Godot 4.5.1 .NET, with MeterPath still exported.

    cd tests/scene
    dotnet build SceneCheck.csproj
    godot --headless --path .

The test project uses a minimal game stub and the actual CombatStats assembly. Only tests populate synthetic meter data. Never install test output in the game. The mod reads Tracker.RunTotals when the fight, run or meter revision changes. It never writes to the meter. Compiled against Book.StS2.RefLib 0.115.0-beta. Tested on macOS with the public beta and Couch Co-op.

## Release staging

With `MeterPath` set, run `bash workshop/stage.sh` from the repository root. Only the mod DLL and manifest belong in Workshop content. The script also stages the cover, description and metadata in `bin/workshop/`. Keep the original publisher workspace and its upload receipts outside Git. Use [Mega Crit’s uploader](https://github.com/megacrit/sts2-mod-uploader) with the existing item ID `3865189688` for updates. No automatic publishing is configured.

## Credits

Keegan's StS2 Damage Meter & Logs (Workshop 3809103316) supplies totals. LCyoutousY's Dynamic Santa Hat 0.4.1 (Workshop 3860231648) supplied rig measurements for the custom paper hat renderer. Neither Workshop package is redistributed here.
