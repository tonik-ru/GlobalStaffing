<!--
    BBA Bottom Sheet
    Developer: Kawsar Ahmed
    Example of use:
      {#if open}
        <BottomSheet bind:open title="here title">
          <div>
            Slotted content here
          </div>
        </BottomSheet>
      {/if}
-->

<script lang="ts">
  import { CupertinoPane } from 'cupertino-pane';
  import { onMount } from 'svelte';
  
  export let open:boolean = false;
  export let className:string = '';
  export let title:string = '';
  export let componentClass:string = '';

  let myPane;

  onMount(()=> {
    myPane = new CupertinoPane('.cupertino-pane', {
      backdrop: true,
      buttonDestroy:true,
      bottomClose:true,
      onBackdropTap: () => destroyPane(),
      onDidDismiss: () => destroyPane(),
    });

    showPane();
  })

  const showPane = () => {
    myPane.present({animate: true});
  }

  const destroyPane = () => {
    open = false; 
    myPane.destroy();
  }

</script>

<div class="bbBottomSheet {className ? className : ''}">
  <div class="cupertino-pane {componentClass ? componentClass : ''}">
      <h2>{title ? title : ''}</h2>
      <div class="content">      
        <slot></slot>
      </div>    
  </div>
</div>


<style>
    .cupertino-pane {
        margin: 5px;
        padding: 10px;
        background-color: rgb(216, 216, 230);
        border-radius: 15px;
        /* height: 100%;  */
    }
    :global(.cupertino-pane-wrapper .destroy-button) {
      top: 20px !important;
      right: 5px !important;
    }

</style>
