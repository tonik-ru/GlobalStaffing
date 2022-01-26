<script lang="ts">
import { derived } from 'svelte/store';


    import {SvgIcon} from '../../services/elements';

    export let type;
    export let className : string = "";

</script>

<span class="bbNFTType {className} ns ni">
    {#if type == 1}
        <span class="d-flex align-items-center justify-items-center gap-2">
            <div class="nft d-flex align-items-center justify-content-center">
                <SvgIcon icon="server" size={16}/>
            </div>
            <span class="nowrap fs80">ASIC Miner</span>
        </span>
    {/if}
</span>


<style>
    .bbNFTType > span > div {border-radius: 50px; padding:2px; width:27px; height:27px;}
    .nft {background-color:#FFDA44; color:var(--text-color); }
</style>