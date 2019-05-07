function addRow() {
    let newRow = document.querySelector(".ct_row.new");
    let newRowFirstInput = newRow.querySelector("input");
    newRow.style.display = "table-row"
    if (newRowFirstInput) { newRowFirstInput.focus(); }
}

function editRow(a, b) {
    let editRow = a.closest(".ct_row");
    editRow.querySelector(".ct_tools_a").style.display = "none";
    editRow.querySelector(".ct_tools_b").style.display = "block";

    let rowInputs = editRow.querySelectorAll("input");
    let rowDrops = editRow.querySelectorAll("select");

    rowInputs.forEach(function (input) {
        
        if (input.type == "checkbox" || input.type == "radio") {
            input.removeAttribute("disabled");
        } else {
            input.removeAttribute("readonly");
        }
    });
    rowDrops.forEach(function (input) {
        input.removeAttribute("disabled");
    });
}

function cancelEdit(a, b) {
    let editRow = a.closest(".ct_row");

    if (!editRow.classList.contains("new")) {

        if (editRow.querySelector(".ct_tools_a")) editRow.querySelector(".ct_tools_a").style.display = "block";
        if (editRow.querySelector(".ct_tools_b")) editRow.querySelector(".ct_tools_b").style.display = "none";

        let rowInputs = editRow.querySelectorAll("input");
        let rowDrops = editRow.querySelectorAll("select");

        rowInputs.forEach(function (input) {
            
            if (input.classList.contains("profile_secret")) {
                input.setAttribute("placeholder", "*******");
            }
            if (input.type == "checkbox" || input.type == "radio") {
                input.setAttribute("disabled", "disabled");
            } else {
                input.setAttribute("readonly", "readonly");
            }
        });
        rowDrops.forEach(function (input) {
            input.setAttribute("disabled", "disabled");
        });
    } else {
        editRow.style.display = "none";
    }
}

$(document).ready(function () {
    $('[data-tooltip!=""]').qtip({ // Grab all elements with a non-blank data-tooltip attr.
        content: {
            attr: 'data-tooltip' // Tell qTip2 to look inside this attr for its content
        },
        position: {
            my: 'bottom center',  // Position my top left...
            at: 'top center', // at the bottom right of...
        },
        style: {
            classes: 'qtip-bootstrap'
        }
    });
});
