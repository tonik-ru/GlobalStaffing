<script lang="ts">
  import Header from '../../../src/components/Header/Header.svelte';
  import {ModalHandler} from '../../../src/services/elements';
</script>

<Header />
<slot />
<ModalHandler uniqueID={1} />