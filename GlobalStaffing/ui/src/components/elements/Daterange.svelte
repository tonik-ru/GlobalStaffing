<!--
    BBA Daterange Picker
    Developer: Kawsar Ahmed
    Example of use:
        <Daterange isRange={true/false} />
-->

<script lang="ts">
  import Litepicker from 'litepicker';
  import 'litepicker/dist/plugins/ranges';
  import { onMount } from 'svelte';
  import { Label, Input } from '../../services/elements'

  export let isRange = false;
  export let label = 'Date';
  
  let ref = null;
  let _ranges : object = {
        singleMode: false,
        numberOfMonths: 2,
        numberOfColumns: 2,
        plugins: ['ranges']     
      };

  onMount(() => {
    if(ref) {
      if(!isRange){
        _ranges = {}
      } 
      const picker = new Litepicker({ 
        element: document.getElementById('litepicker'),
        ..._ranges        
      });
    }

  })

</script>

<div class="">
  <Label text={label}/>
  <Input bind:this={ref} type="text" class="form-control" id="litepicker" />
  <!-- <input bind:this={ref} type="text" class="form-control" id="litepicker" /> -->
</div>

<style>

  :root {
    --litepicker-is-start-color-bg: var(--bs-blue) !important; 
    --litepicker-is-end-color-bg: var(--bs-blue) !important;
    --litepicker-is-today-color: var(--litepicker-day-color) !important;
  }

  :global(.litepicker[data-plugins*="ranges"] > .container__main > .container__predefined-ranges){
    width: 100px !important;
  }

  :global(.litepicker[data-plugins*="ranges"] > .container__main > .container__predefined-ranges) {
    width: 140px !important;
    padding-left: 20px;
    padding-top: 15px;
    background-color: #f5f5f5;
  }

  :global(.litepicker[data-plugins*="ranges"][data-ranges-position="left"] > .container__main > .container__predefined-ranges button) {
    cursor: pointer;
    font-weight: 500;
    color: #6e7178;
    padding: 4px;
  }

  :global(.litepicker .container__days .day-item.is-today) {
    background-color: var(--litepicker-is-in-range-color);
  }


</style>


  