<!--
  BBA Wallets
  Developer: Nejc Fleimisch Bezlaj
  Example of use:
  
-->

<script lang="ts">
  import { onMount } from 'svelte';

  import {Dropdown} from '../../services/elements';
  import {accounts,availableAssets} from '../../services/utilities/stores'

  onMount(async ()=> {
    
  });

  const focusInput = (selectedValue) => {
    // if (!selectedValue) return;

    // let ddIn = document.querySelector<HTMLInputElement>(".phDDIn");
    // if (ddIn) ddIn.focus()
  }

  let tmr;
  const handleInput = () => {
    // clearTimeout(tmr)
    // setTimeout(()=> {
    //     if (phoneNumber.indexOf(phoneCode) > -1) {
    //         phoneNumber = phoneNumber.replace(phoneCode,"");
    //     }
    // },100)
  }

</script>

{#if $accounts && $availableAssets}
  <Dropdown size="lg" search accounts={$accounts.accounts} availableAssets={$availableAssets} {...$$restProps} />
{/if}

<style>
  
</style>