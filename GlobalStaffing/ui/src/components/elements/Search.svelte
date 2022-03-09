<!--
    BBA Search
    Developer: Kawsar Ahmed
    Example of use:
        <Search element="element id or class" child="child class name inside the parent" />

-->
<script lang="ts">
  import { SvgIcon, Input } from '../../services/elements';
  import { mobilesearch } from '../../services/utilities/general';
  import { createEventDispatcher, onMount } from 'svelte'; 

  export let className = "";
  export let componentClass = "";
  export let element : string = '';
  export let child : string = ''; // child elements class name
  export let size : string = ''; // child elements class name
  export let autoFocus = undefined;
  export let searchString = '';
  export let isExpanded = true; // for SearchExpand
  export let maxWidth = undefined;

  let isSearching = false;
  let hasResult = [];
  let recSearchTmr;

  const dispatch = createEventDispatcher();

  const getElement = (idClass) => {
    return document.getElementById(idClass) || document.getElementsByClassName(idClass)[0];
    // need to fix for multiple parent 
  }

  const handleSearch = () => {
    clearTimeout(recSearchTmr);

    recSearchTmr = setTimeout( () => {
        isSearching = true;
        hasResult = [];

        let _element = getElement(element),
        _child = _element && _element.querySelectorAll<HTMLElement>(`.${child}`);
        if (_child.length == 0) _child = _element && _element.querySelectorAll<HTMLElement>(`#${child}`);
        if (_child.length == 0) _child = _element && _element.querySelectorAll(`${child}`); // node type selected
        _child && _child.forEach( element => {
            if (element.textContent.toLowerCase().indexOf(searchString.toLowerCase()) >= 0){
                element.classList.remove("dn-i")
                hasResult.push(1);
            }else{
                element.classList.add("dn-i")
            }
        });

        setTimeout(function () {
            isSearching = false;
            dispatch("complete");
        }, 150);
    }, 1);
  }

  const clearSearch = () => {
    searchString = '';
    handleSearch();
  }

  const closeMobileSearch = () => {
    clearSearch();
    $mobilesearch.search = false;

  }

  onMount(() => {
	  if($mobilesearch.search){
		  // auto scroll to the search elements functionality
		var elemSearch = <HTMLElement>getElement('bbSearch'),
			elem = <HTMLElement>getElement(element),
			topBar = elem.offsetTop - elemSearch.offsetHeight;

		window.scroll({
			top: topBar - 30,
			behavior: 'smooth'
		});
	  }
  })

  $: {
    //will false only for SearchExpand component
    if(!isExpanded && hasResult.length == 0 && searchString){
      clearSearch();
    }
  }

</script>

<div class="bbSearch {className}" style="{maxWidth && isExpanded ? "width:"+maxWidth+"px" : ""}">
  <div class="p-r">
    <div class="searchIcon p-a ms-3 l-t50 ns ni z3" style="width:16px; height:16px;">
      {#if isSearching}
        <SvgIcon icon="animated-fixed-loader" className="svg-16 align-vt" />
      {:else}
        <SvgIcon icon="search-find" className="svg-16 align-vt" />
      {/if}
    </div>
    <Input type="text" autoFocus={autoFocus} size={size} id="recSearchA" componentClass="pl40 {componentClass}" bind:value={searchString} onKeyDown="{handleSearch}" placeholder="Search..." autocomplete="off" />

    {#if searchString != '' && isExpanded}
      <span class="p-a z3 top-50 translate-middle-y " style="right: 10px; cursor: pointer;" on:click={clearSearch}>
        <span class="bg-default p5 br-100 d-flex justify-content-center align-items-center" style="width:24px; height:24px;">
          <SvgIcon icon="close" className="svg-10 p0 m0" />
        </span>
      </span>
    {/if}

    {#if searchString == '' && $mobilesearch.search }
      <span class="p-a z3 top-50 translate-middle-y " style="top:28%; right: 5px; cursor: pointer;" on:click={closeMobileSearch}>
        <span class="bg-default p5 br-100 d-flex justify-content-center align-items-center" style="width:24px; height:24px;">
          <SvgIcon icon="close" className="svg-13 p0 m0" />
        </span>
      </span>
    {/if}
  </div>
</div>

<style>
  :global(.gs_cmw #recSearchA.form-control) {background:var(--bg-default); border-radius: 25px;}
</style>