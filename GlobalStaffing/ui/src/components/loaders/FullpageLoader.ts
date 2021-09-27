export default function fullPageLoader(open=true){
    if (open) {
        console.log("loader open");
        
        document.body.style.opacity = "0.5";
    } else {
        console.log("loader close");
        document.body.style.opacity = "1";
    }
}