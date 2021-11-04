<!--
    BBA Image
    Developer: Kawsar
    Example of use:
        	<Image src="/ui/src/ContentTheme/1/altStyle-1.jpg" height="200px" width="400px" alt="image alt"/>

-->

<script lang="ts">

  import SvgIcon from './SvgIcon.svelte';

  export let src: string = '';
  export let alt: string = '';
  export let className: string = '';
  export let width: string = '300px';
  export let height: string = '100px';

  let isLoading = false;
  
  const onload = el => {
    isLoading = true;
    el.addEventListener('load', () => {
      // setTimeout(() => {
      //   isLoading = false;
      // }, 1000);
      isLoading = false;
    })
  }
  
</script>

<div class="bg-lightgrey d-flex align-items-center justify-content-center" style="height: {height}; width: {width};">
  {#if isLoading}
    <div class="d-flex w-100 justify-content-center align-self-center position-absolute">
      <SvgIcon icon="animated-fixed-loader" size="md" />
    </div>
  {/if}

  <img use:onload {src} {alt} class="{className}" class:isLoading {height} {width} >
</div>
 
<style>

  .isLoading {
    opacity: 0;
  }

</style>