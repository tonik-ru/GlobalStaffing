
/**
 * @roxi/routify 2.18.3
 * File generated Tue Apr 19 2022 15:49:28 GMT+0200 (Central European Summer Time)
 */

export const __version = "2.18.3"
export const __timestamp = "2022-04-19T13:49:28.613Z"

//buildRoutes
import { buildClientTree } from "@roxi/routify/runtime/buildRoutes"

//imports


//options
export const options = {}

//tree
export const _tree = {
  "root": true,
  "children": [
    {
      "isFallback": true,
      "path": "/_fallback",
      "component": () => import('../src/pages/_fallback.svelte').then(m => m.default)
    },
    {
      "isPage": true,
      "path": "/accounts",
      "id": "_accounts",
      "component": () => import('../src/pages/accounts.svelte').then(m => m.default)
    },
    {
      "isPage": true,
      "path": "/helpdesk",
      "id": "_helpdesk",
      "component": () => import('../src/pages/helpdesk.svelte').then(m => m.default)
    },
    {
      "isIndex": true,
      "isPage": true,
      "path": "/index",
      "id": "_index",
      "component": () => import('../src/pages/index.svelte').then(m => m.default)
    },
    {
      "isPage": true,
      "path": "/invoices",
      "id": "_invoices",
      "component": () => import('../src/pages/invoices.svelte').then(m => m.default)
    },
    {
      "isPage": true,
      "path": "/login",
      "id": "_login",
      "component": () => import('../src/pages/login.svelte').then(m => m.default)
    },
    {
      "isPage": true,
      "path": "/settings",
      "id": "_settings",
      "component": () => import('../src/pages/settings.svelte').then(m => m.default)
    },
    {
      "isPage": true,
      "path": "/users",
      "id": "_users",
      "component": () => import('../src/pages/users.svelte').then(m => m.default)
    },
    {
      "isPage": true,
      "path": "/wallets",
      "id": "_wallets",
      "component": () => import('../src/pages/wallets.svelte').then(m => m.default)
    }
  ],
  "isLayout": true,
  "path": "/",
  "id": "__layout",
  "component": () => import('../src/pages/_layout.svelte').then(m => m.default)
}


export const {tree, routes} = buildClientTree(_tree)

