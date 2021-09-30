<!--
    BBA SvgIcon
    Developer: Kawsar Ahmed
    Example of use:
        <Icon icon="close-white" size="md" fill="blue" />
-->

<script lang="ts">

import 'external-svg-loader';

export let icon : string = ''; // icon name from icons folder only. 
export let size : string = ''; // sizes are sm, md, lg
export let iconAlign : string = '' // for parent component of SvgIcon, like Button
export let className = "";

//made compatible even if icon name passed with/wihtout .svg extension
$: icon = icon.replace(/\.svg+$/g, "")
$: size = size ? size : 'sm'
$: iconAlign = iconAlign ? iconAlign : 'left'

//subfolder icons can be used by mentioning folder name like icon="crypto/btc"
const _source = '/ui/src/content/icons/';

</script>

<style>

  .sm {
    width: 32px;
    height: 32px;
  }

  .md {
    width: 45px;
    height: 45px;
  }

  .lg {
    width: 90px;
    height: 90px;
  }

  .button-xs {width:auto; max-width: 19px; height: 19px;}
  .button-sm {width:auto; max-width: 15px; height: 15px;}
  .button-sm.left, .button-xs.left {margin-right: 6px;}
  .button-sm.right, .button-xs.right {margin-left: 6px;}
  .button-md {width:auto; max-width: 19px; height: 19px;}
  .button-lg {width:auto; max-width: 19px; height: 19px;}

  .left {
    margin-right: 10px;
  }

  .right {
    margin-left: 10px;
  }

</style>

<svg
  data-src="{_source}{icon}.svg"
  fill="currentColor"
  class="{iconAlign} {size} {className}"
  {...$$restProps}
/>
