When to use: Anything applying styles, classes, custom classes; styling standard

import '../app.css'; (\src\app.css) <-- tailwind
import '$lib/css/all.css'; <-- project's css framework and some boostrap frames (avoid bootstrap as we're moving to tailwind)

Prefer predefined reusable framework classes in webapp.css files and tailwind css over making new classes in <styles> tag of each svelte file
