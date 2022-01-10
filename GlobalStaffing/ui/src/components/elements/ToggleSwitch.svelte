<!--
    BBA ToggleSwitch
    Developer: Kawsar Ahmed
    Example of use:
		<ToggleSwitch bind:value />
       
-->

<script lang="ts">

  export let label:string = '';
  export let value:boolean = false;

	let randomN = Math.floor(Math.random() * 10000);  

</script>

<div class="bbToggleSwitch checkbox switcher">
  <label for="switch{randomN}">
    <input type="checkbox" id="switch{randomN}" value="" bind:checked={value}>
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
	 width: 51px;
	 height: 28px;
	 background: #e1e1e1;
	 border: 1px solid #eee;
	 border-radius: 50px;
	 transition: all 0.3s ease-in-out;
}
 div.checkbox.switcher label input + span small, div.radio.switcher label input + span small {
	 position: absolute;
	 display: block;
	 width: 50%;
	 height: 100%;
	 background: #fff;
	 border-radius: 50%;
	 transition: all 0.3s ease-in-out;
	 left: 0;
}
 div.checkbox.switcher label input:checked + span, div.radio.switcher label input:checked + span {
	 background: #71c462;
	 border-color: #71c462;
}
 div.checkbox.switcher label input:checked + span small, div.radio.switcher label input:checked + span small {
	 left: 50%;
}

</style>