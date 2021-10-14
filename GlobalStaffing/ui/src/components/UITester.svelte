<script type="ts">
    import fetch from '../services/utilities/fetch';
    import Input from '../components/elements/Input.svelte';
    import Dropdown from '../components/elements/Dropdown.svelte';
    import Button from '../components/elements/Button.svelte';
    import jsonViewer from '../services/utilities/jsonViewer'

    let APIType="POSTJSON"
    let APIUrl = "usersTransactionApprovalRules";
    let APIParameters = "id=1&something=2";
    let APIres = Promise.resolve(null);
    let prettyPrint = true;
    let sAPIURL = localStorage.getItem("APIUrl") != null ? JSON.parse(localStorage.getItem("APIUrl")) : [];
    let sAPIPar = localStorage.getItem("APIParameters") != null ? JSON.parse(localStorage.getItem("APIParameters")) : [];

    // When you get more student information, you should:
    const pushToStorage = function (name = "tempStorage", value) {
        var students = JSON.parse(localStorage.getItem(name)) || [];
        if (students.filter(e => e.name == value).length > 0) return;
        if (students.length > 5) {
            students.pop();
        }
        students.unshift({name: value});
        localStorage.setItem(name, JSON.stringify(students));
    }

    async function APIPost() {
        if (APIType == "POSTJSON") {
            let object = JSON.parse(APIParameters);
            fetch.POSTJSON(APIUrl,object).then(res=> {
                APIres = res.json();
            });
        } else if (APIType == "POST") {
            fetch.POST(APIUrl,APIParameters).then(res=> {
                APIres = res.json();
            });
        } else {
            fetch.GET(APIUrl).then(res=> {
                APIres = res.json();
                
            });
        }
        if (APIUrl != "") {
            pushToStorage("APIUrl", APIUrl);
            sAPIURL = JSON.parse(localStorage.getItem("APIUrl"));
        }
        if (APIParameters != "") {
            pushToStorage("APIParameters", APIParameters);
            sAPIPar = JSON.parse(localStorage.getItem("APIParameters"));
        }
    }

    let pastAPIURL;
    let pastAPIPar;
    $: if (pastAPIURL) {
        APIUrl = pastAPIURL
    }
    $: if (pastAPIPar) {
        APIParameters = pastAPIPar
    }


</script>

<div class="APITester">

    <h3 style="font-size:22px; margin:10px 0 40px;">API Tester</h3>
    
    <div class="row tight">
        <div class="col-2"></div>
        <div class="col-3">
            {#if sAPIURL.length > 0}
            <select id="pastAPIURL" class="form-select mb-1" bind:value={pastAPIURL} >
                {#each sAPIURL as item}
                    <option value={item["name"]}>{ item["name"].substring(0, 80)}</option>
                {/each}
            </select>
            {/if}
        </div>
        <div class="col-3">
            {#if sAPIPar.length > 0}
            <select id="pastAPIPar" class="form-select mb-1" bind:value={pastAPIPar}>
                {#each sAPIPar as item}
                    <option value={item["name"]}>{ item["name"].substring(0, 80)}</option>
                {/each}
            </select>
            {/if}
        </div>
        <div class="col-3"></div>
    </div>

    <div class="row tight">
        <div class="col-2">
            <Dropdown className="w100" componentClass="tiny" bind:selectedValue={APIType} items={[
                {text: "POSTJSON", value: "POSTJSON", selected: true},
                {text: "POST", value: "POST"},
                {text: "GET", value: "GET" }
            ]}/>
        </div>
        <div class="col-3">
            <Input placeholder="API URL..." bind:value={APIUrl} selectAll/>
        </div>
        <div class="col-3">
            <Input placeholder="API Parameters..." bind:value={APIParameters} selectAll />
        </div>
        <div class="col-3">
            <Button className="Test" text="{APIType} API" kind="primary" style="min-width:120px" onClick={()=> APIPost()} />
            <Button kind="default" text="Clear" className="ml-2" onClick={()=>APIres=Promise.resolve(null)}/>
        </div>
    </div>

    {#await APIres}
        Waiting...
    {:then data} 
        {#if data != null}
        <div class="APIRes">
            <span class="dt p5">Pretty Print: <input type="checkbox" bind:checked={prettyPrint} /></span>
            <pre id="json" style="white-space:normal;">
                {#if prettyPrint}
                    {@html jsonViewer(data, true)}
                {:else}
                {JSON.stringify(data)}
                {/if}
            </pre>
            
        </div>
        {/if}
    {/await}

</div>


<style>
.APIRes {font-size: 15px; padding:15px;}


</style>
