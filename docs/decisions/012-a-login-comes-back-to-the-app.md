# 012: A platform's login opens in the browser and comes back to the app

Decided 2026-12-24.

Connecting a platform opens its login in the player's own browser, and so does a payment. The app listens on a port of this PC that
nothing else can reach. After the login the site sends the browser there with a word, and the app takes the login for its own
account with that word. So it's never for another account the browser happens to be logged in to. The app sends the browser on to
the page of the site's that came with it, which says what came of the login.

**Why.** Google doesn't allow its login in an app's window, and nobody should type a password where no address shows.
