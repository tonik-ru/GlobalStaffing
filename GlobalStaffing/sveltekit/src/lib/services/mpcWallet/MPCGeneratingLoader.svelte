<script lang="ts">
    import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
</script>

<div class="d-flex ai-c jc-c flex-column gap-1 p-r">
    <div class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 overflow-hidden">
        <div class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 p-4">
            <CubeLoader />
            <h6 class="mt-2 mb-0">Creating Your Wallet</h6>
            <span class="t-6 fs80 lh-1">This may take a few minutes</span>
        </div>
        <CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={3} />
    </div>
</div>