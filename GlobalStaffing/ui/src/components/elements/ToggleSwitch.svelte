<!--
    BBA ToggleSwitch
    Developer: Kawsar Ahmed
    Example of use:
		<ToggleSwitch bind:value />
       
-->

<script lang="ts">
	//import { onDestroy } from "svelte";

    export let label:string = '';
    export let value:any = false;
	export let disabled:boolean = false;

	let randomN = Math.floor(Math.random() * 10000);  

	// onDestroy(() => {
	// 	value = false;
	// });

</script>

<div class="bbToggleSwitch checkbox switcher c-p">
  <label for="switch{randomN}" class="c-p" class:opacity-50={disabled} >
    <input type="checkbox" id="switch{randomN}" value="" bind:checked={value} {disabled} >
    <span><small></small></span>
    <small>{label}</small>
  </label>
</div>

<style>

 div.checkbox.switcher label *, div.radio.switcher label * {
	 vertical-align: middle;
}
 div.checkbox.switcher label input, div.radio.switcher label input {
	 display: none;
}
 div.checkbox.switcher label input + span, div.radio.switcher label input + span {
	 position: relative;
	 display: inline-block;
	 margin-right: 10px;
	 width: 46px;
	 height: 26px;
	 background: #e1e1e1;
	 border: 1px solid #eee;
	 border-radius: 50px;
	 transition: all 0.18s ease-in-out;
}
 div.checkbox.switcher label input + span small, div.radio.switcher label input + span small {
	 position: absolute;
	 display: block;
	 height: 90%;
	 left: 1px;
	 top: 1px;
	 background: #fff;
	 border-radius: 50%;
	 transition: all 0.18s ease-in-out;
	 width: 50%;
}
 div.checkbox.switcher label input:checked + span, div.radio.switcher label input:checked + span {
	 background: #71c462;
	 border-color: #71c462;
}
 div.checkbox.switcher label input:checked + span small, div.radio.switcher label input:checked + span small {
	 left: 47%;
}

</style>