<!--
    BBA Image
    Developer: Kawsar
    Example of use:
        	<Image src="/ui/public/contentTheme/1/altStyle-1.jpg" height="200px" width="400px" alt="image alt"/>

-->

<script lang="ts">

  import { SvgIcon } from '../../services/elements'
  
  export let src: string = '';
  export let alt: string = '';
  export let className: string = '';
  export let componentClass: string = '';
  export let width: string = '';
  export let height: string = '';

  let isLoading = false;
  
  const onload = el => {
    isLoading = true;
    el.addEventListener('load', () => {
      isLoading = false;
    })
  }
  
</script>

<div class="{isLoading ? "bg-lightgrey" : ""} d-flex align-items-center justify-content-center {className}" >
  {#if isLoading}
    <div class="d-flex w-100 justify-content-center align-self-center p-a">
      <SvgIcon icon="animated-fixed-loader" size="md" />
    </div>
  {/if}

  <img use:onload {src} {alt} class="{componentClass}" class:isLoading={isLoading} width={width ? width : undefined} height={height ? height : undefined}  {...$$restProps} >
</div>
 
<style>

  .isLoading {
    opacity: 0;
  }

</style>