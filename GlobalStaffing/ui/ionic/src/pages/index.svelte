<script>
  // import { goto } from "@roxi/routify";

  // $goto('/login');
  import TwoFactorVerifyModal from '../components/modals/TwoFactorVerifyModal.svelte';

  let value;
  let checked;
</script>
<div>
  <TwoFactorVerifyModal bind:value={value} bind:checked={checked} />
</div>
<style>

</style>