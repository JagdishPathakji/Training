> This file contains information about Event listeners and Event Bubbling

### 3 ways to attach events
- HTML attribute: 
    <button onclick="sayHi()"> Hi Button </button>
    - Mixes HTML and JS
    - Harder to maintain
- DOM Property:
    btn.onclick = fn
    - simple but only allows 1 handler
    - assigning a second overwrites first
- addEventListener
    btn.addEventListener("click", fn)
    - lets you attach multiple handlers to the same element

### Events and when it fires
click - user clicks the element
change - input value changes and he user leaves the input or presses enter
input - real time keystroke
dblclick - user double clicks the element
mousedown - mouse button is pressed down 
mouseup - mouse button is released
mouseenter - cursor enters the element
mouseleave - cursor leaves the element
mousemove - cursor moves over the element

### Event object
An event is a plain JavaScript object that the browser creates automatically every time something happens (a click, keystroke, input change, scroll, etc.).

##### How it looks for a click event
PointerEvent {
  type: "click",                 // What kind of event happened
  target: button#btn,            // Exact element the user clicked
  currentTarget: button#btn,     // Element this listener is attached to
  timeStamp: 4521.8,             // Milliseconds since page loaded
  bubbles: true,                 // Does it bubble up to parent elements?
  cancelable: true,              // Can event.preventDefault() stop it?
  clientX: 142,                  // Mouse X position in the viewport
  clientY: 88,                   // Mouse Y position in the viewport
  ctrlKey: false,                // Was Ctrl held down?
  shiftKey: false,               // Was Shift held down?
  // ...plus methods:
  preventDefault: ƒ(),
  stopPropagation: ƒ()
}   

### Event Bubbling
In HTML, elements are nested inside each other like boxes inside boxes.
Consider this html
```html
<document>
    <body>
        <div id="card">
            <button id="btn">
```
When you click button, the click event does not stop at the button. It bubbles upward through every parent element all the way to document.
    button#btn fires first
    div#card fires second
    body fires third
    document fires last

### event.target vs event.currentTarget
- event.target: the exact element you actually clicked (never changes as the event bubbles up)
- event.currentTarget: The element whose addEventListener is currently running (changes at each step as the event bubbles up).

If you click <button#btn> and have a listener on <div#card>:
    event.target is button#btn
    event.currentTarget is div#card

### event.stopPropogation and event.preventDefault()
- event.stopPropogation() - stops the event from bubbling up to the parent elements.
- event.preventDefault() - stops the browser's built-in default action for that element. For example stopping a <form> from refreshing the page on submit, or stopping an <a> link from navigating away.

