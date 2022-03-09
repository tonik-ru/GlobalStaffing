<!--
  BBA Wallets
  Developer: Nejc Fleimisch Bezlaj
  Example of use:
  
-->

<script lang="ts">
  import { onMount } from 'svelte';

  import {Dropdown} from '../../services/elements';
  import {availableAssets} from '../../services/utilities/stores'

  export let accounts = [];
  export let hideZeroAccounts = false;

  onMount(async ()=> {

  });

  $: {
    console.log("wallets process");
    
    if (accounts.length > 0 && hideZeroAccounts) {
      let pAccounts = [];

      for (let a of accounts) {
        if (a.balanceFiat > 1) {
          pAccounts.push(a);
        }
      }

      accounts = pAccounts;
    }

  }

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

{#if accounts.length > 0 && $availableAssets}
  <Dropdown size="lg" search accounts={accounts} availableAssets={$availableAssets} {...$$restProps} />
{/if}

<style>
  
</style>