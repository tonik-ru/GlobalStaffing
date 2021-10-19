<script lang="ts">
  import { onMount } from "svelte";

//   export let query;
  export let type : string = '';

  if (type) type = type.replace(/\s/g, '').trim();
  
  let mql;
  let mqlListener;
  let wasMounted = false;
  let matches = false;

  let sizes = { // we can modify here
        'mobile': '(max-width: 767px)',
        'tablet': '(min-width: 768px)',
        'desktop': '(min-width: 992px)',
        'desktop,tablet': '(min-width: 768px)',
    }

  onMount(() => {
      wasMounted = true;
      return () => {
          removeActiveListener();
      };
  });

  $: {
      if (wasMounted) {
          removeActiveListener();
          addNewListener();
      }
  }

  // by default its for 'desktop', also handle if we pass typo value for type
  $: type = sizes.hasOwnProperty(type) ? type : 'desktop';
  $: query = sizes[type];

  function addNewListener() {
      mql = window.matchMedia(query);
      mqlListener = v => matches = v.matches;
      mql.addListener(mqlListener);
      matches = mql.matches;
  }

  function removeActiveListener() {
      if (mql && mqlListener) {
          mql.removeListener(mqlListener);
      }
  }
</script>

{#if matches}
    <slot />
{/if}