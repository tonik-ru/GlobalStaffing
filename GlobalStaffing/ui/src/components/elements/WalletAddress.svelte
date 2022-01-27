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
  
  let walletAddress = address;
  if (shorten || (shortenMobile && $device.mobile)) {
    walletAddress = truncate(address)
  }

  let showFull = false;
  const showFulladdress = () => {
    if (!showFull) {
      walletAddress = address;
      showFull = true;
    } else {
      walletAddress = truncate(address)
      showFull = false;
    }

  }

const showEnd = el => {
  el.focus();

    // Move the cursor to the end
    const length = el.value.length;
    el.setSelectionRange(length, length);
} 

</script>

<div class="bbWA {showFull ? "w100" : ""} {className}">
  <div class="d-flex flex-row justify-content-start align-items-{!showFull || tiny ? "center" : "stretch"} gap-{showFull || tiny ? "1" : "2"}">
    {#if !showFull} 
      <div class="fs90">{walletAddress}</div>
    {:else}
      {#if !tiny}
        <input value={walletAddress} readonly class="form-control fs85 small-text" use:showEnd/>
      {:else}
        <span class="fs90 lh-1">{walletAddress}</span>
      {/if}
    {/if}
    <div class="d-flex nowrap ns {!tiny ? "gap-1" : "wa_btn_g"}">
      {#if (shorten || (shortenMobile && $device.mobile) )&& !showFull}
        <Button kind="default" icon="apart" iconSize={tiny ? 12 : "sm"} size={tiny ? "xxs": "sm"} onClick={showFulladdress} />
      {/if}
      <Button kind="default" icon="clipboard" iconSize={tiny ? 12 : "sm"} size={tiny ? "xxs": "sm"} data-tip="Copy to Clipboard" clipboard={address} />
    </div>
  </div>
</div>

<style>
  :global(.wa_btn_g button) {margin-right:2px;}
</style>