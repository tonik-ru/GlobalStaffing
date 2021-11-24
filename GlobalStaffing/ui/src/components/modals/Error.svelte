<script lang="ts">
    import {Modal} from '../../services/elements';
    import { createEventDispatcher } from 'svelte';

    export let open = false;
    export let title = "Error Occurred";
    export let text = "";
    export let data=[];
    export let width=800;

    data = [{"captcha":false,"block":false,"status":0,"errors":[{"ID":"critical","Value":"System.Exception: {\"description\":\"App token not found\",\"code\":401,\"correlationId\":\"req-3e484d8e-492d-4c5a-b208-65a471d5684d\",\"errorCode\":4001,\"errorName\":\"app-token-not-found\"}\r\n   at SumSub.SumSubClient.<SendPost>d__43.MoveNext() in D:\\Projects\\GlobalStaffing\\SumSub\\SumSubClient.cs:line 709\r\n--- End of stack trace from previous location where exception was thrown ---\r\n   at System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()\r\n   at System.Runtime.CompilerServices.TaskAwaiter.HandleNonSuccessAndDebuggerNotification(Task task)\r\n   at SumSub.SumSubClient.<>c__DisplayClass24_0.<<GetAccessTokenAsync>b__0>d.MoveNext() in D:\\Projects\\GlobalStaffing\\SumSub\\SumSubClient.cs:line 254\r\n--- End of stack trace from previous location where exception was thrown ---\r\n   at System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw()\r\n   at System.Runtime.CompilerServices.TaskAwaiter.HandleNonSuccessAndDebuggerNotification(Task task)\r\n   at SumSub.SumSubClient.GetAccessToken(String userId) in D:\\Projects\\GlobalStaffing\\SumSub\\SumSubClient.cs:line 46\r\n   at GlobalStaffing.restUsers.CheckKYC() in D:\\Projects\\GlobalStaffing\\GlobalStaffing\\SiteControler\\restUsers.vb:line 1082","Value2":null,"Value3":null,"Value4":null}],"waitingURL":null,"data":null,"lookup":null,"lauc":"wdV9JP32FiauN1fKt0zkTQ==","lld":"wftzi6JVzmRIIPENjE5BCZjS404fPqxNWsSNONhwdkg=","lad":"wftzi6JVzmRIIPENjE5BCWoLBlNtTXKt7bPt1Ky+1kZlBUY9WyYzpLsspLrmJiKrylUWpsRtokelNjL4UIIQZ5LReaDWygkIGRta9ZTSzC4="}]
data = data.pop();
    let systemError = false;
    //let multiSEData = undefined;
    
    if (data && data.length > 0 && data[0].ID) {
        if (data[0].ID == "info") {
            // info error type doesn't show a error box to user, instead it's used by code to handle it uniquely
            open = false;
        } else {
            systemError = true;
        }

    }

    if (!systemError && data["errors"] && data["errors"].length == 1) {
        if (data["errors"][0].Value.length < 80) {
            title = data["errors"][0].Value;
        } else {
            title = "Error Occurred";
            text = data["errors"][0].Value;
        }
    }


    const dispatch = createEventDispatcher();
</script>


{#if open}
<svelte:component bind:open={open} this={Modal} title={title} kind="error" text={text} {...$$restProps} {width} on:close={()=> dispatch("close")}>
    {#if systemError}
        <span class="db mb-1 text-wrap text-break fs80 sysError">{data[0]["Value"]}</span>
    {:else if data["errors"] && data["errors"].length > 1}
        {#each data["errors"] as error}
            <span class="db mb-1 text-wrap text-break text-center">{error["Value"]}</span>
        {/each}
    {/if}
</svelte:component>
{/if}

<style>
    .sysError {max-height: 300px; overflow: auto;}
</style>

<svelte:options accessors={true}/>