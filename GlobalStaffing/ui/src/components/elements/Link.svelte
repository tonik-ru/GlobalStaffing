<!--
    BBA SvgIcon
    Developer: Kawsar Ahmed
    Example of use:
        <Link url="https://google.com" icon="close-white" icon_align="right" text="Click here to visit" />
-->

<script lang="ts">
  import {SvgIcon} from '../../services/elements';

  export let icon : string = '';
  export let icon_size : string = 'small';
  export let icon_align : string = 'left'; // default is left
  export let url : string = '';
  export let text : string = 'Visit';
  export let style : string = '';
  export let link_color : string = 'primary';

</script>

<span class="btn" style={style != "" ? style : undefined}>
  {#if icon && icon_align == 'left' }
    <SvgIcon icon={icon} size={icon_size}/>
  {/if}

  <a class="p-1 link-{link_color}" href="{url}" {...$$restProps}>{text}</a>

  {#if icon && icon_align == 'right'}
    <SvgIcon icon={icon} size={icon_size}/>
  {/if}
</span>