<script lang="ts">

  import {device} from '../../services/utilities/general'
  export let type : string = '';

  if (type) type = type.replace(/\s/g, '').trim();

</script>

{#if
  ($device.mobile && type == "mobile") ||
  ($device.tablet && type == "tablet") ||
  ($device.desktop && type == "desktop") ||
  (($device.desktop || $device.tablet) && (type == "desktop,tablet" || type == "tablet,desktop")) ||
  (($device.mobile || $device.tablet) && (type == "mobile,tablet" || type == "tablet,mobile"))
  }
    <slot />
{/if}