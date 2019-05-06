function addProfile() {
    let newRow = document.querySelector(".ct_row.new");
    let newRowFirstInput = newRow.querySelector("input");
    newRow.style.display = "table-row"
    if (newRowFirstInput) { newRowFirstInput.focus(); }
}

function editProfile(a, b) {
    let editRow = a.closest(".ct_row");
    editRow.querySelector(".ct_tools_a").style.display = "none";
    editRow.querySelector(".ct_tools_b").style.display = "block";

    let rowInputs = editRow.querySelectorAll("input, select");
    rowInputs.forEach(function (input) {
        input.removeAttribute("disabled");
    });
}

function cancelEdit(a, b) {
    let editRow = a.closest(".ct_row");
    editRow.querySelector(".ct_tools_a").style.display = "block";
    editRow.querySelector(".ct_tools_b").style.display = "none";

    let rowInputs = editRow.querySelectorAll("input, select");
    rowInputs.forEach(function (input) {
        input.setAttribute("disabled", "disabled");
    });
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
