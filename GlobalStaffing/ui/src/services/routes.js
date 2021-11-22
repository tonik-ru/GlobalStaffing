// Components

import Dashboard from '../components/Dashboard/Dashboard.svelte'
import Settings from '../components/routed/Settings.svelte'
import NotFound from '../components/routed/NotFound.svelte'

// Export the route definition object
export default {
    // Exact path
    // Handle here asp.net routed file
    '/': Dashboard,
    '/abc': Settings,

    // Catch-all, must be last
    '*': NotFound,
}