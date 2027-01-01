# 015: The player's camera

Decided 2027-01-01.

A camera gets on a stream, or into the site's page, after a yes in a box of the app's. Enter is No.

- **On streams: the player is asked once for each camera** (`camera`, 004). The app writes that down where no page can
  (`cameras.json`), and streams no other one, whatever a page says.
- **In a page: they're asked each time** (`mirror`). That's for the box where they place the camera on their stream's picture and see
  themselves there. The browser in the window gives a page of the site the camera from that yes until the box closes, the page is
  left, a stream starts or a newer version takes over, and keeps nothing of it. A page that films already keeps the camera when it's
  only forbidden from then on. So the app ends the program that films for it, one of this window's browser.
- **It's off as soon as the game is closed**, however long the stream still waits for that (008): the player thinks it's over, and would
  be seen. It's on again with the game, or when they keep the stream on without it.
- A camera that's pulled out goes off the stream, and comes back when it's plugged in. One that gives no picture is opened again
  every 8 seconds, as another program may have had it and OBS tries only once; every other time in its own size, as not every camera
  has the one in the setup. The page hears what can't be seen (`unseen`).
- **Its sound is never on a stream.** With some makers' cameras OBS opens the microphone in them by itself, so it's told of another
  one, which isn't there.
- The window's title says when the player can be seen.
- The list of cameras is Windows' own, the one OBS goes by. The app reads their names there and opens none for that: no light goes on.

**Why.** Whoever gets into the site is trusted with a game (005), not with a room. They could pick the camera, start a stream and say
yes in a page for the player; in a box of the app's only the one who sits at the PC can.
