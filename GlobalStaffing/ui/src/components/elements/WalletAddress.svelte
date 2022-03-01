<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->

<script lang="ts">

  import { Button} from '../../services/elements';
  import {device} from '../../services/utilities/general';
  import {truncate} from '../../services/utilities/format'
  export let address = "";
  export let className = "";
  export let shorten = false;
  export let shortenMobile = true;
  export let tiny = false;
  
  let ref;
  let copied = false;
  let walletAddress = address;
  if (shorten || (shortenMobile && $device.mobile)) {
    walletAddress = truncate(address)
  }

  // let showFull = false;
  // const showFulladdress = () => {
  //   if (!showFull) {
  //     walletAddress = address;
  //     showFull = true;
  //   } else {
  //     walletAddress = truncate(address)
  //     showFull = false;
  //   }

  // }

const showEnd = el => {
  el.focus();

    // Move the cursor to the end
    const length = el.value.length;
    el.setSelectionRange(length, length);
} 

const handleCopy = () => {
    let minW = ref.
    copied = true;
    setTimeout(()=>{
        copied = false;
    },2000 )
}
</script>

<div bind:this={ref} class="bbWA c-p {className}" class:active={copied} on:click|preventDefault|stopPropagation={handleCopy}>
  <div class="d-flex flex-row justify-content-start align-items-center gap-2">
    <div class="fs90">
        {#if !copied}
            {walletAddress}
        {:else}
        <span class="width:100%; text-align:center;">Address Copied</span>
        {/if}
    </div>
    <!-- {#if !showFull} 
    {:else}
      {#if !tiny}
        <input value={walletAddress} readonly class="form-control fs85 small-text" use:showEnd/>
      {:else}
        <span class="fs90 lh-1">{walletAddress}</span>
      {/if}
    {/if} -->
    <!-- <div class="d-flex nowrap ns {!tiny ? "gap-1" : "wa_btn_g"}"> -->
      <!-- {#if (shorten || (shortenMobile && $device.mobile) )&& !showFull}
        <Button kind="default" icon="apart" iconSize={tiny ? 12 : "sm"} size={tiny ? "xxs": "sm"} onClick={showFulladdress} />
      {/if} -->
      <!-- <Button kind="default" icon="clipboard" iconSize={tiny ? 12 : "sm"} size={tiny ? "xxs": "sm"} data-tip="Copy to Clipboard" clipboard={address} /> -->
    <!-- </div> -->
  </div>
</div>

<style>
  :global(.wa_btn_g button) {margin-right:2px;}

  /* DESKTOP */
    @media (min-width: 992px) {
        .bbWA {transition: all 0.2s ease; line-height: 1; padding:1px 0;}
        .bbWA:hover, .bbWA.active {background: var(--bg-primary); color:var(--bg-primary-text); border-radius: 25px; padding: 3px 6px; line-height: 0.8;}
    }
</style>