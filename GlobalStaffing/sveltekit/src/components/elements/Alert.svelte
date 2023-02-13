<script lang="ts">
    export let text: string;
    export let kind: string = 'primary';
    export let className: string = '';
</script>

<div class="bbAlert alert-{kind} {className} " role="alert">
    {text}
</div>

<style>
    .bbAlert {
        border: 1px solid transparent;
        border-radius: 0.25rem;
        padding: 0.5rem 0.5rem;
        position: relative;
    }
</style>
