
/**
 * @roxi/routify 2.18.5
 * File generated Mon May 02 2022 19:31:45 GMT+0200 (Central European Summer Time)
 */

export const __version = "2.18.5"
export const __timestamp = "2022-05-02T17:31:45.850Z"

//buildRoutes
import { buildClientTree } from "@roxi/routify/runtime/buildRoutes"

//imports


//options
export const options = {}

//tree
export const _tree = {
  "root": true,
  "ownMeta": {
    "preload": "proximity",
    "bundle": true
  },
  "children": [
    {
      "isFallback": true,
      "meta": {
        "$$bundleId": "__layout_svelte.js",
        "recursive": true,
        "preload": "proximity",
        "prerender": true
      },
      "path": "/_fallback",
      "component": () => import('./__layout_svelte.js').then(m => m.__fallback)
    },
    {
      "isPage": true,
      "meta": {
        "$$bundleId": "__layout_svelte.js",
        "recursive": true,
        "preload": "proximity",
        "prerender": true
      },
      "path": "/accounts",
      "id": "_accounts",
      "component": () => import('./__layout_svelte.js').then(m => m._accounts)
    },
    {
      "isIndex": true,
      "isPage": true,
      "meta": {
        "$$bundleId": "__layout_svelte.js",
        "recursive": true,
        "preload": "proximity",
        "prerender": true
      },
      "path": "/index",
      "id": "_index",
      "component": () => import('./__layout_svelte.js').then(m => m._index)
    },
    {
      "isPage": true,
      "meta": {
        "$$bundleId": "__layout_svelte.js",
        "recursive": true,
        "preload": "proximity",
        "prerender": true
      },
      "path": "/login",
      "id": "_login",
      "component": () => import('./__layout_svelte.js').then(m => m._login)
    },
    {
      "isPage": true,
      "meta": {
        "$$bundleId": "__layout_svelte.js",
        "recursive": true,
        "preload": "proximity",
        "prerender": true
      },
      "path": "/settings",
      "id": "_settings",
      "component": () => import('./__layout_svelte.js').then(m => m._settings)
    }
  ],
  "isLayout": true,
  "meta": {
    "preload": "proximity",
    "bundle": true,
    "$$bundleId": "__layout_svelte.js",
    "recursive": true,
    "prerender": true
  },
  "path": "/",
  "id": "__layout",
  "component": () => import('./__layout_svelte.js').then(m => m.__layout)
}


export const {tree, routes} = buildClientTree(_tree)

