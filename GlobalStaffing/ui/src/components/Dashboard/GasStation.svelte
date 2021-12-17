<script lang="ts">
  import { onMount } from 'svelte';
  import {Gas} from './services'
  
  const gas = new Gas;

  onMount(() => {
    getGas();
  })

  const getGas = () => {
    gas.getGas('USD')
    .then(res => {
      console.log(res)
    })
  }

</script>

<div class="d-flex flex-column mt-5 gap-2 mb-4 bg-lightgrey">
  <span class="flex-break fs-4 fw-bold mt-3 ms-2 mms-0">Gas Station</span>
  <span class="flex-break fs-6 text-secondary ms-2 fw-600 mms-0">Blockchain Gas Prices</span>

  <div class="d-flex flex-row px-2 mp0">
      <div class="d-flex flex-fill shadow-ticket d-flex flex-column bg-white p-4 me-2">
          <span class="text-center mfs110 fs-5">
            <span class="fw-bold">$56.4</span> &nbsp; <span class="text-secondary fw-bold">49 gwei</span>
          </span>
          <span class="text-center text-secondary mfs90">
            ERC20 Blockchain
          </span>

      </div>
      <div  class="d-flex flex-fill shadow-ticket d-flex flex-column bg-white p-4 ms-2">
          <span class="text-center mfs110 fs-5">
            <span class="fw-bold">$56.4</span> &nbsp; <span class="text-secondary fw-bold">96 sat</span>
          </span>
          <span class="text-center text-secondary mfs90">
            Bitcoin Blockchain
          </span>
      </div>
  </div>

  <span class="flex-break fs-6 text-secondary ms-2 mt-5 fw-600 mms-0">Escrow Account</span>
  <div class="d-flex flex-row px-2 mp0">
      <div class="col shadow-ticket d-flex bg-white p-3">
          <span class="d-flex">
            Your Account Balance: <span class="fw-bold"> &nbsp; $34</span>
          </span>
          <span class="badge rounded-pill btn-default justify-content-end align-items-end text-secondary">
            Manage
          </span>

      </div>
  </div>

</div>

<style>
  .fw-600 {
    font-weight: 600;
  }

</style>