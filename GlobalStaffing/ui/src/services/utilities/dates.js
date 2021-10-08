export class Dates {
    static DueDays(initDate,dueDate) {
        const oneDay = 24 * 60 * 60 * 1000; // hours*minutes*seconds*milliseconds
        const firstDate = new Date(dueDate).getTime();
        const secondDate = new Date(initDate).getTime();

        const dueD = Math.round(Math.abs((firstDate - secondDate) / oneDay));
        return "Due in " + dueD + " day" + (dueD > 1 ? "s" : "");
    }
}
