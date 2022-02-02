<script lang="ts">
  import { onMount } from 'svelte';
  import {Gas} from '../../../../src/components/Dashboard/services';
  import {ModalHandler} from '../../../../src/services/elements';
  import { ActivityLoader } from '../../../../src/services/loaders';
  import { FormatString } from '../../../../src/services/utilities/format';
  import { accountInformation, gasInfo } from '../../../../src/services/utilities/stores'
  import HeatCharts from './HeatCharts.svelte'

  const gas = new Gas;

  let activeModal = false;
  let modalComponent;
  let gasData = null;
  let ERC20unit = null;
  let ERC20usdc = null;
  let BTCunit = null;
  let BTCusdc = null;

  onMount(() => {

    if($gasInfo && $gasInfo.gasPrices && $gasInfo.gasPrices.length > 0) {
      $gasInfo.gasPrices.forEach(gas => {
        if(gas.ID.includes('ERC20unit') ) {
          ERC20unit = gas.Value;
        }
        if(gas.ID.includes('ERC20usdc') ) {
          ERC20usdc = gas.Value;
        }
        if(gas.ID.includes('BTCunit') ) {
          BTCunit = gas.Value;
        }
        if(gas.ID.includes('BTCusdc') ) {
          BTCusdc = gas.Value;
        }
      });
    }

  })

  const getGas = (coinCode) => {
    if(['ETH', 'BTC'].includes(coinCode)){
      gas.getGas(coinCode)
      .then(res => {
        gasData = res;
        // openModal();
      })
    }
  }

  const openModal = () => {
    activeModal = !activeModal;
    // if (activeModal) {
    //     import('../elements/Modal.svelte').then(component => {
    //         modalComponent = component.default;
    //     });
    // }
  }

</script>

<div class="d-flex flex-column mt-5 gap-2 mb-4">
  <span class="flex-break t-6 mb-1 dt w100">Gas Station</span>
  <span class="flex-break t-6 mb-1 dt w100 muted fs90">Blockchain Gas Prices</span>

  {#if ERC20usdc && BTCusdc }
  <div class="d-flex flex-row mp0 mb-3">
      <div class="d-flex flex-fill shadow-ticket b-r d-flex flex-column bg-white p-4 me-2 cursor-p h-primary" on:click={()=> getGas('ETH')}>
          <span class="text-center mfs110 fs100">
            <span class="t-6">{ERC20usdc}</span>&nbsp; <span class="muted t-4">{ERC20unit}</span>
          </span>
          <span class="text-center muted fs80">
            ERC20 Blockchain
          </span>

      </div>
      <div  class="d-flex flex-fill shadow-ticket b-r d-flex flex-column bg-white p-4 ms-2 cursor-p h-primary" on:click={()=> getGas('BTC')}>
          <span class="text-center mfs110 fs100">
            <span class="t-6">{BTCusdc}</span>&nbsp; <span class="muted t-4">{BTCunit}</span>
          </span>
          <span class="text-center muted fs80">
            Bitcoin Blockchain
          </span>
      </div>
  </div>
  {:else}
    <ActivityLoader/>
  {/if}
  <span class="flex-break t-6 mb-1 dt w100 muted fs90">Your Gas Account</span>

  <div class="d-flex flex-row mp0">
      <div class="col shadow-ticket b-r d-flex justify-content-between bg-white p-3">
          <span class="d-flex align-items-center">
            <span class="muted fs80 lh-1">Balance: </span><span class="t-6"> &nbsp; {FormatString.Currency($accountInformation.escrow)}</span>
          </span>
          <span class="d-flex">
            <a href='/Billing' class='btn btn-xxxs round btn-default fr mmt--1'>Manage</a>
          </span>
    
      </div>
  </div>

</div>


{#if gasData && gasData.activeModal } 
  <ModalHandler type="PageEmpty" bind:open={gasData.activeModal} width=700 kind="crystal" >
      <HeatCharts bind:chartData={gasData.gasPrices} />
  </ModalHandler>
{/if}

<style>
  .cursor-p {
    cursor: pointer;
  }

</style>