<script lang="ts">
  import Header from '../components/Header/Header.svelte';

</script>

<ion-app>
  <ion-split-pane content-id="main">
    <Header />
    <div class="ion-page" id="main">
      <slot />
    </div>
  </ion-split-pane>
</ion-app>