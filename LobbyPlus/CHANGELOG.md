# 1.2.0
- Added a Lobby+ tab to the lobby creation menu for editing the loaded config.
    - Configs can be made, copied, renamed and deleted there.
    - Changes count for the lobby you're about to start, and are written to the file when you press Save config.
    - The server name, type, voice chat, max players, maps and modes you pick in the game's own tabs are part of the config too.
- Added a Lobby+ button to the pause menu for editing your lobby while hosting, with Apply for this lobby only, and Save and apply to keep the changes.
    - It can also be opened with a key, set in the game's Controls settings. It starts unbound.
- Added WinnerItemSpam, for turning off the item spam without having to clear its list of items.
- WinnerItemSpamItems now takes the names of items instead of their ids, or '*' for every item.
    - Ids in your configs are replaced with names the first time each config loads.
    - Items added by other mods can be listed too.
    - Items can be listed more than once to drop more often, or given a number in the new menus.
- The Lobby+ config option in the lobby creation menu is now a dropdown.
    - Config files you add, rename or remove show up the next time you open the list.
    - A Reload button loads the selected config again after you edit its file.
- Switching configs updates the map and mode buttons in place instead of recreating them.
- Files in the config folder that aren't .cfg files are no longer listed as configs.
- Fixed commas and backslashes in MOTDs and messages getting split or multiplied each time the config loaded. Configs that were already damaged have to be corrected by hand.
- Fixed WinnerItemSpamItems using every item when left empty.
- Fixed !loadlobby creating a new config when you misspell a name. It also ignores case now.
- Fixed the lobby's name not changing when switching configs in game with MOTD cycling disabled.
- Fixed an interrupted auto start countdown continuing where it left off the next time.
- Fixed MaxPlayersSlider being able to go past 250 when edited while the game is running.
    - The max players slider also follows it right away now.
- Now depends on CrabDevKit 1.5.0.

# 1.1.1
- Moved Utilities to CrabDevKit, now depends on CrabDevKit.

# 1.1.0
- Updated several internal parts of LobbyPlus to make the source code neater.

# 1.0.2
- Fixed a bug where LobbyPlus could (and would with a default config) add the Waiting Room and Practice modes as playable modes, leading to the game sometimes picking those modes and sending everyone back to the Waiting Room. Thanks for pointing this out Albion xD

# 1.0.1
- Limited the max players slider to 250, as that is the maximum Steam states that lobbies can support (though with the connection issues that amount will probably never be reached), and Crab Game itself is only designed to support up to 256 players in a lobby, even though Steam shouldn't support those last 6 players.
- Fixed an error caused by only entering one option in for death, kill, server, or MOTD messages. If you only entered one, it would throw an error when getting the second random option, and caused some weird behavior around death/kill messages.
- Fixed the MOTD not properly updating the lobby's name if you disabled MOTD cycling.

# 1.0.0
- Initial release.