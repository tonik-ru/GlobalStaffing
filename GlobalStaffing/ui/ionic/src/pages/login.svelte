<script>
  import { goto } from "@roxi/routify";
  import { onMount } from 'svelte';
  import {getSessionSettings} from '../../../src/main-shared';
  import Login from '../components/Login/Login.svelte';

  onMount(async ()=> {
    const settings = await getSessionSettings();
    if (settings && settings.isLoggedIn) {
      $goto('/');
    }
  });
</script>

<Login />