<script lang="ts">

  import {Table,Device} from './../../services/elements'

</script>

<div class="grid_regular borderRadius shadow-normal">
  <Table {...$$restProps}>
    <slot />
  </Table>
</div>

<div class="grid_regular borderRadius shadow-normal">
  <div class="dataGrid">
    <slot />
  </div>
</div>


<style>
  :global(.grid-header) {width:100%; flex-flow: row wrap; height:50px; align-content: space-evenly; border-top: 1px solid #dfe2ef; border-bottom: 1px solid #dfe2ef; background: #f7f8fa; color: #6a7286; font-size:14px; font-weight: bold;}
  :global(.grid-header .flex-column:first-child) {padding-left:20px;}
  :global(.grid-header .flex-column:last-child) {padding-right:20px;}
  :global(.grid-row) {width:100%; flex-flow: row wrap; border-bottom: 1px solid var(--border-color-light);}
  :global(.grid-row:hover) {box-shadow: 0 0 26px -8px rgb(16 61 138 / 13%);}
  :global(.grid-row:nth-child(2n+1)) { background: #fcfcfc;}
  :global(.grid-row .flex-column:first-child) {padding-left:20px;}
  :global(.grid-row .flex-column:last-child) {padding-right:20px;}
  :global(.grid-row .flex-column.action) {padding-right:5px;}
  :global(.flex-column) {flex:1; padding: 17px 9px;}
</style>