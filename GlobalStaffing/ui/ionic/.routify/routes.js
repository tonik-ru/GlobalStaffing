
/**
 * @roxi/routify 2.18.3
 * File generated Fri Jan 07 2022 14:22:47 GMT-0500 (Eastern Standard Time)
 */

export const __version = "2.18.3"
export const __timestamp = "2022-01-07T19:22:47.753Z"

//buildRoutes
import { buildClientTree } from "@roxi/routify/runtime/buildRoutes"

//imports


//options
export const options = {}

//tree
export const _tree = {
  "name": "root",
  "filepath": "/",
  "root": true,
  "ownMeta": {},
  "absolutePath": "src/pages",
  "children": [
    {
      "isFile": true,
      "isDir": false,
      "file": "_fallback.svelte",
      "filepath": "/_fallback.svelte",
      "name": "_fallback",
      "ext": "svelte",
      "badExt": false,
      "absolutePath": "C:/globalStaffing/GlobalStaffing/ui/ionic/src/pages/_fallback.svelte",
      "importPath": "../src/pages/_fallback.svelte",
      "isLayout": false,
      "isReset": false,
      "isIndex": false,
      "isFallback": true,
      "isPage": false,
      "ownMeta": {},
      "meta": {
        "recursive": true,
        "preload": false,
        "prerender": true
      },
      "path": "/_fallback",
      "id": "__fallback",
      "component": () => import('../src/pages/_fallback.svelte').then(m => m.default)
    },
    {
      "isFile": true,
      "isDir": false,
      "file": "index.svelte",
      "filepath": "/index.svelte",
      "name": "index",
      "ext": "svelte",
      "badExt": false,
      "absolutePath": "C:/globalStaffing/GlobalStaffing/ui/ionic/src/pages/index.svelte",
      "importPath": "../src/pages/index.svelte",
      "isLayout": false,
      "isReset": false,
      "isIndex": true,
      "isFallback": false,
      "isPage": true,
      "ownMeta": {},
      "meta": {
        "recursive": true,
        "preload": false,
        "prerender": true
      },
      "path": "/index",
      "id": "_index",
      "component": () => import('../src/pages/index.svelte').then(m => m.default)
    },
    {
      "isFile": false,
      "isDir": true,
      "file": "Login",
      "filepath": "/Login",
      "name": "Login",
      "ext": "",
      "badExt": false,
      "absolutePath": "C:/globalStaffing/GlobalStaffing/ui/ionic/src/pages/Login",
      "children": [
        {
          "isFile": true,
          "isDir": false,
          "file": "KYC.svelte",
          "filepath": "/Login/KYC.svelte",
          "name": "KYC",
          "ext": "svelte",
          "badExt": false,
          "absolutePath": "C:/globalStaffing/GlobalStaffing/ui/ionic/src/pages/Login/KYC.svelte",
          "importPath": "../src/pages/Login/KYC.svelte",
          "isLayout": false,
          "isReset": false,
          "isIndex": false,
          "isFallback": false,
          "isPage": true,
          "ownMeta": {},
          "meta": {
            "recursive": true,
            "preload": false,
            "prerender": true
          },
          "path": "/Login/KYC",
          "id": "_Login_KYC",
          "component": () => import('../src/pages/Login/KYC.svelte').then(m => m.default)
        },
        {
          "isFile": true,
          "isDir": false,
          "file": "Login.svelte",
          "filepath": "/Login/Login.svelte",
          "name": "Login",
          "ext": "svelte",
          "badExt": false,
          "absolutePath": "C:/globalStaffing/GlobalStaffing/ui/ionic/src/pages/Login/Login.svelte",
          "importPath": "../src/pages/Login/Login.svelte",
          "isLayout": false,
          "isReset": false,
          "isIndex": false,
          "isFallback": false,
          "isPage": true,
          "ownMeta": {},
          "meta": {
            "recursive": true,
            "preload": false,
            "prerender": true
          },
          "path": "/Login/Login",
          "id": "_Login_Login",
          "component": () => import('../src/pages/Login/Login.svelte').then(m => m.default)
        },
        {
          "isFile": true,
          "isDir": false,
          "file": "Register.svelte",
          "filepath": "/Login/Register.svelte",
          "name": "Register",
          "ext": "svelte",
          "badExt": false,
          "absolutePath": "C:/globalStaffing/GlobalStaffing/ui/ionic/src/pages/Login/Register.svelte",
          "importPath": "../src/pages/Login/Register.svelte",
          "isLayout": false,
          "isReset": false,
          "isIndex": false,
          "isFallback": false,
          "isPage": true,
          "ownMeta": {},
          "meta": {
            "recursive": true,
            "preload": false,
            "prerender": true
          },
          "path": "/Login/Register",
          "id": "_Login_Register",
          "component": () => import('../src/pages/Login/Register.svelte').then(m => m.default)
        }
      ],
      "isLayout": false,
      "isReset": false,
      "isIndex": false,
      "isFallback": false,
      "isPage": false,
      "ownMeta": {},
      "meta": {
        "recursive": true,
        "preload": false,
        "prerender": true
      },
      "path": "/Login"
    },
    {
      "isFile": true,
      "isDir": false,
      "file": "Login.svelte",
      "filepath": "/Login.svelte",
      "name": "Login",
      "ext": "svelte",
      "badExt": false,
      "absolutePath": "C:/globalStaffing/GlobalStaffing/ui/ionic/src/pages/Login.svelte",
      "importPath": "../src/pages/Login.svelte",
      "isLayout": false,
      "isReset": false,
      "isIndex": false,
      "isFallback": false,
      "isPage": true,
      "ownMeta": {},
      "meta": {
        "recursive": true,
        "preload": false,
        "prerender": true
      },
      "path": "/Login",
      "id": "_Login",
      "component": () => import('../src/pages/Login.svelte').then(m => m.default)
    }
  ],
  "isLayout": false,
  "isReset": false,
  "isIndex": false,
  "isFallback": false,
  "meta": {
    "recursive": true,
    "preload": false,
    "prerender": true
  },
  "path": "/"
}


export const {tree, routes} = buildClientTree(_tree)

