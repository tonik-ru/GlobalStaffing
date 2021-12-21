<script lang="ts">
  import { onMount } from 'svelte';
  import {Gas} from './services'
  import HeatCharts from './HeatCharts.svelte'
  import { FormatString } from '../../services/utilities/format';
  import { accountInformation, gasInfo } from '../../services/utilities/stores'
  import ActivityLoader from '../loaders/ActivityLoader.svelte';
    
  const gas = new Gas;

  let active = false;
  let modalComponent;
  let gasData = null;
  let ERC20unit = null;
  let ERC20usdc = null;
  let BTCunit = null;
  let BTCusdc = null;

  onMount(() => {

    if($gasInfo && $gasInfo.gasPrices.length > 0) {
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
        openModal();
      })
    }
  }

  const openModal = () => {
    active = !active;
    if (active) {
        import('../elements/Modal.svelte').then(component => {
            modalComponent = component.default;
        });
    }
  }

</script>

<div class="d-flex flex-column mt-5 gap-2 mb-4 bg-lightgrey">
  <span class="flex-break fs-4 fw-bold mt-3 ms-2 mms-0">Gas Station</span>
  <span class="flex-break fs-6 muted ms-2 fw-600 mms-0">Blockchain Gas Prices</span>

  {#if ERC20usdc && BTCusdc}
  <div class="d-flex flex-row px-2 mp0">
      <div class="d-flex flex-fill shadow-ticket d-flex flex-column bg-white p-4 me-2 cursor-p" on:click={()=> getGas('ETH')}>
          <span class="text-center mfs110 fs-5">
            <span class="fw-bold">{ERC20usdc}</span>&nbsp; <span class="muted fw-bold">{ERC20unit}</span>
          </span>
          <span class="text-center muted mfs90">
            ERC20 Blockchain
          </span>

      </div>
      <div  class="d-flex flex-fill shadow-ticket d-flex flex-column bg-white p-4 ms-2 cursor-p" on:click={()=> getGas('BTC')}>
          <span class="text-center mfs110 fs-5">
            <span class="fw-bold">{BTCusdc}</span>&nbsp; <span class="muted fw-bold">{BTCunit}</span>
          </span>
          <span class="text-center muted mfs90">
            Bitcoin Blockchain
          </span>
      </div>
  </div>
  {:else}
    <ActivityLoader/>
  {/if}
  <span class="flex-break fs-6 muted ms-2 mt-5 fw-600 mms-0">Escrow Account</span>

  <div class="d-flex flex-row px-2 mp0">
      <div class="col shadow-ticket d-flex justify-content-between bg-white p-3">
          <span class="d-flex">
            Your Account Balance: <span class="fw-bold"> &nbsp; {FormatString.Currency($accountInformation.escrow)}</span>
          </span>
          <span class="d-flex">
            <a href='/Billing' class='btn btn-xxxs round btn-default fr mmt--1'>Manage</a>
          </span>
    
      </div>
  </div>

</div>


{#if active && modalComponent}
    <svelte:component this={modalComponent} bind:open={active} width=700 kind="crystal" message singleAction >
        <div class="">
           <HeatCharts bind:chartData={gasData} />
        </div>
    </svelte:component>
{/if}

<style>
  .fw-600 {
    font-weight: 600;
  }

  .cursor-p {
    cursor: pointer;
  }

</style>