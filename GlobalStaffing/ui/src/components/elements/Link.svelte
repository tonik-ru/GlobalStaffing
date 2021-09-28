<!--
    BBA Link
    Developer: Kawsar Ahmed
    Example of use:
        <Link url="https://google.com" icon="close-white" iconAlign="right" text="Click here to visit" />
-->

<script lang="ts">
  import {SvgIcon} from '../../services/elements';

  export let icon : string = '';
  export let iconSize : string = 'sm';
  export let iconAlign : string = 'left'; // default is left
  export let url : string = '#'; // TODO make 'url' required field
  export let text : string = 'Visit';
  export let style : string = '';
  export let linkColor : string = 'primary';

</script>

<span class="btn" style={style != "" ? style : undefined}>
  {#if icon != '' && (iconAlign == 'left' || iconAlign == "both-side") }
    <SvgIcon {icon} size={iconSize} {iconAlign}/>
  {/if}

  <a class="p-1 link-{linkColor}" href="{url}" {...$$restProps}>{text}</a>

  {#if icon != '' && (iconAlign == 'right' || iconAlign == "both-side")}
    <SvgIcon {icon} size={iconSize} {iconAlign}/>
  {/if}
</span>