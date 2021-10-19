<script lang="ts">

  export let type : string = '';

  if (type) type = type.replace(/\s/g, '').trim();
  
  let matches = false;
  let mediaQueryList;

  let sizes = { // we can modify here
    'mobile': '(max-width: 767px)',
    'tablet': '(min-width: 768px)',
    'desktop': '(min-width: 992px)',
    'desktop,tablet': '(min-width: 768px)',
  }

  // by default its for 'desktop', also handle if we pass typo value for type
  $: type = sizes.hasOwnProperty(type) ? type : 'desktop';
  $: query = sizes[type];

  function handleChange(e) {
    matches = mediaQueryList.matches;
  }

  $: {
    if (mediaQueryList) mediaQueryList.removeListener(handleChange);
    mediaQueryList = window.matchMedia(query);
    mediaQueryList.addListener(handleChange);

    handleChange(mediaQueryList);
  }
  
</script>

{#if matches}
    <slot />
{/if}