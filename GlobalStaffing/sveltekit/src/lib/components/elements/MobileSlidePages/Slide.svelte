<script lang="ts">
    export let slideWidthPercent: number = 100;
</script>

<div id="bbPSSlide" class="slide" style="width: {slideWidthPercent}%; flex-shrink: 0;">
    <slot></slot>
</div>

<style>
    .slide {
        height: 100%;
        overflow-y: auto;
        -webkit-overflow-scrolling: touch; 
        position: relative; 
    }
</style>
