<script type="ts">
    import fetch from '../services/utilities/fetch';
    import Input from '../components/elements/Input.svelte';
    import Dropdown from '../components/elements/Dropdown.svelte';
    import Button from '../components/elements/Button.svelte';

    let APIType="POST"
    let APIUrl = "/api/Site/usersTransactionApprovalRules";
    let APIParameters = "id=1&something=2";
    let APIres = Promise.resolve(null);
    async function APIPost() {
        if (APIType == "POST") {
            fetch.POST(APIUrl,APIParameters).then(res=> {
                APIres = res.json();
                
            });
        } else {
             fetch.GET(APIUrl,APIParameters).then(res=> {
                APIres = res.json();
                
            });
        }
    }

</script>

<div class="APITester">

    <h3>API Tester</h3>
    <div class="df w70">
        <Dropdown className="w25 mr-2" bind:selectedValue={APIType} items={[
				{text: "POST", value: "POST", selected: true},
				{text: "GET", value: "GET" }
        ]}/>
        <Input placeholder="API URL..." bind:value={APIUrl} selectAll/>
        <Input placeholder="API Parameters..." className="mx-2" bind:value={APIParameters} selectAll />
        <Button className="Test" text="POST API" kind="primary" style="min-width:120px" onClick={()=> APIPost()} />
        <Button kind="default wire black" text="Clear" className="ml-2" onClick={()=>APIres=Promise.resolve(null)}/>
    </div>

    {#await APIres}
        Waiting...
    {:then data} 
        {#if data != null}
        <div class="APIRes">
            {JSON.stringify(data)}
        </div>
        {/if}
    {/await}

</div>


<style>
.APIRes {font-size: 13px; padding:15px;}

</style>
