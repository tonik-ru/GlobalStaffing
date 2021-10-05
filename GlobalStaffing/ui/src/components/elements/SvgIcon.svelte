<!--
    BBA SvgIcon
    Developers: Kawsar Ahmed, Nejc Fleimisch Bezlaj
    Example of use:
        <Icon icon="close-white" size="md" fill="blue" />
-->

<script lang="ts">

import 'external-svg-loader';

export let icon : string = ''; // icon name from icons folder only. 
export let size : string = ''; // sizes are sm, md, lg
export let iconAlign : string = '' // for parent component of SvgIcon, like Button
export let className = "";
export let coinCode : string = ""; // if coinCode exists icon will be replaced with crypto coin logo
export let showCoinCode = coinCode != "" ? true : false // will show coin code text next to icon

//made compatible even if icon name passed with/wihtout .svg extension
$: icon = coinCode == "" ? icon.replace(/\.svg+$/g, "") : coinCode.replace(/\.svg+$/g, "").toLocaleLowerCase()
$: size = size ? size : 'sm'

//subfolder icons can be used by mentioning folder name like icon="crypto/btc"
let _source = coinCode == "" ? '/ui/src/content/icons/' : '/ui/src/content/icons/crypto/';


</script>

<style>

  .xs {
    width: 22px;
    min-width: 22px;
    height: 22px;
  }

  .sm {
    width: 32px;
    min-width: 32px;
    height: 32px;
  }

  .md {
    width: 45px;
    min-width: 45px;
    height: 45px;
  }

  .lg {
    width: 90px;
    min-width: 90px;
    height: 90px;
  }

  .button-xs {width:auto; max-width: 19px; height: 19px; min-width: 19px;}
  .button-sm {width:auto; max-width: 15px; height: 15px; min-width: 15px;}
  .button-sm.left, .button-xs.left {margin-right: 6px;}
  .button-sm.right, .button-xs.right {margin-left: 6px;}
  .button-md {width:auto; max-width: 19px; height: 19px; min-width: 19px;}
  .button-lg {width:auto; max-width: 19px; height: 19px; min-width: 19px;}

  .left {
    margin-right: 10px;
  }
  .iconOnly.left {margin-right: 0;}
  
  .right {
    margin-left: 10px;
  }
  .iconOnly.right {margin-left: 0;}

</style>
{#if showCoinCode}
<span class="d-flex i-vc nowrap">
  {#key icon}
  <svg
  data-src="{_source}{icon}.svg"
  data-unique-ids="disabled"
  data-css-scoping="disabled"
  fill="currentColor"
  class="{iconAlign} {size} {className}"
  {...$$restProps}
  />
  {/key}
  <span class="ms-1 nowrap lh-1">{coinCode}</span>
</span>
{:else}
{#key icon}
  <svg
    data-src="{_source}{icon}.svg"
    data-unique-ids="disabled"
    data-css-scoping="disabled"
    fill="currentColor"
    class="{iconAlign} {size} {className}"
    {...$$restProps}
  />
  {/key}
{/if}

